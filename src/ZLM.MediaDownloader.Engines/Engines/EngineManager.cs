using System.Globalization;
using System.IO.Compression;
using System.Net.Http.Json;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using ZLM.MediaDownloader.Engines.Processes;

namespace ZLM.MediaDownloader.Engines.Engines;

public enum EngineId { YtDlp, FFmpeg, Deno }

public sealed record ReleaseInfo(string Tag, string AssetName, string DownloadUrl, long Size, string Sha256, DateTimeOffset Published);

public sealed record InstalledEngine(string Tag, string AssetName, string Sha256, DateTimeOffset Published, string Version);

public sealed record EngineStatus(EngineId Id, InstalledEngine? Installed, ReleaseInfo? Latest, bool HasPrevious, string Source, string? Error)
{
    public bool IsInstalled => Installed is not null;
    /// <summary>Also when the record of what is installed was lost: then the newest one is installed afresh.</summary>
    public bool UpdateAvailable => Latest is not null && !string.Equals(Installed?.Sha256, Latest.Sha256, StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Installs, updates, verifies and rolls back the engines, from their official GitHub releases only.
/// Each file is checked against the SHA-256 digest GitHub publishes for the release asset, against the maker's signature
/// where there is one, and by a working self-test, before it is used.
/// Layout: engines/&lt;name&gt;/current and engines/&lt;name&gt;/previous (one step of rollback). An engine is swapped only while
/// nothing uses the engines (<see cref="UseAsync"/>), and a swap cut short (power loss) is completed at the next start (<see cref="Recover"/>).
/// </summary>
public sealed class EngineManager(AppPaths paths, HttpClient http)
{
    /// <summary>"stable" or "nightly" (yt-dlp only).</summary>
    public string YtDlpChannel { get; set; } = "stable";
    /// <summary>A yt-dlp release tag to install instead of the newest (e.g. "2026.11.01"); null = newest.</summary>
    public string? YtDlpPinnedTag { get; set; }

    /// <summary>Release tags are letters, digits, dots, dashes and underscores; anything else is ignored (it goes into a URL).</summary>
    public static bool IsValidTag(string? tag) => !string.IsNullOrWhiteSpace(tag) && tag.Length <= 64 && tag.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_');

    private static readonly bool Win = OperatingSystem.IsWindows();
    private static string Exe(string name) => Win ? name + ".exe" : name;

    public static string Name(EngineId id) => id switch { EngineId.YtDlp => "yt-dlp", EngineId.FFmpeg => "ffmpeg", _ => "deno" };

    public string Repo(EngineId id) => id switch
    {
        EngineId.YtDlp => YtDlpChannel == "nightly" ? "yt-dlp/yt-dlp-nightly-builds" : "yt-dlp/yt-dlp",
        EngineId.FFmpeg => "yt-dlp/FFmpeg-Builds",
        _ => "denoland/deno",
    };

    public string CurrentDir(EngineId id) => Path.Combine(paths.Engines, Name(id), "current");
    private string PreviousDir(EngineId id) => Path.Combine(paths.Engines, Name(id), "previous");
    /// <summary>SHA-256 of a release that proved faulty here and was rolled back: not installed again.</summary>
    private string RejectedFile(EngineId id) => Path.Combine(paths.Engines, Name(id), "rejected.txt");
    /// <summary>The newest FFmpeg release accepted here, beside current and previous: neither a rollback nor a lost folder lowers it.</summary>
    private string AcceptedFile(EngineId id) => Path.Combine(paths.Engines, Name(id), "accepted.json");
    /// <summary>Sites the current release has read successfully, one host per line.</summary>
    private string ProvenFile(EngineId id) => Path.Combine(CurrentDir(id), "proven.txt");
    /// <summary>Raised after an automatic rollback, with the engine and the rejected release tag.</summary>
    public event Action<EngineId, string>? RolledBack;
    /// <summary>Raised when a damaged or missing engine works again, with the engine and where the good copy came from.</summary>
    public event Action<EngineId, string>? Repaired;
    /// <summary>Whether a damaged engine may be fetched again by itself (the user's "check engines automatically").</summary>
    public Func<bool> MayInstall { get; set; } = () => false;

    private readonly object _gate = new();
    private int _users;
    private TaskCompletionSource? _swap; // set while an engine is being replaced
    private TaskCompletionSource? _idle; // set while a replacement waits for the last user

    /// <summary>Held by every analysis and download: no engine is replaced under it. Waits while one is being replaced (a moment).</summary>
    public async Task<IDisposable> UseAsync(CancellationToken ct)
    {
        while (true)
        {
            Task wait;
            lock (_gate)
            {
                if (_swap is null) { _users++; return new Release(() => { lock (_gate) { if (--_users == 0) _idle?.TrySetResult(); } }); }
                wait = _swap.Task;
            }
            await wait.WaitAsync(ct).ConfigureAwait(false);
        }
    }

    private async Task<IDisposable> ExclusiveAsync(CancellationToken ct)
    {
        while (true)
        {
            Task wait;
            lock (_gate)
            {
                if (_swap is null && _users == 0)
                {
                    _swap = new(TaskCreationOptions.RunContinuationsAsynchronously);
                    return new Release(() => { lock (_gate) { var s = _swap; _swap = null; s!.TrySetResult(); } });
                }
                if (_swap is null && _idle is null or { Task.IsCompleted: true }) _idle = new(TaskCreationOptions.RunContinuationsAsynchronously);
                wait = _swap?.Task ?? _idle!.Task;
            }
            await wait.WaitAsync(ct).ConfigureAwait(false);
        }
    }

    private sealed class Release(Action done) : IDisposable
    {
        private Action? _done = done;
        public void Dispose() => Interlocked.Exchange(ref _done, null)?.Invoke();
    }

    /// <summary>Completes a swap that a crash or a power loss cut in half: an engine without a usable current copy gets its previous one back.</summary>
    public void Recover()
    {
        foreach (var id in Enum.GetValues<EngineId>())
        {
            if (IsReady(id) || !HasPrevious(id)) continue;
            try
            {
                if (Directory.Exists(CurrentDir(id))) Directory.Delete(CurrentDir(id), true);
                Directory.Move(PreviousDir(id), CurrentDir(id));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // still missing: installed again
        }
    }

    private bool HasPrevious(EngineId id) => ExeFiles(id).All(f => File.Exists(Path.Combine(PreviousDir(id), f)));

    public string YtDlpPath => Path.Combine(CurrentDir(EngineId.YtDlp), Exe("yt-dlp"));
    public string FfmpegPath => Path.Combine(CurrentDir(EngineId.FFmpeg), Exe("ffmpeg"));
    public string FfprobePath => Path.Combine(CurrentDir(EngineId.FFmpeg), Exe("ffprobe"));
    public string DenoPath => Path.Combine(CurrentDir(EngineId.Deno), Exe("deno"));

    public bool IsReady(EngineId id) => ExeFiles(id).All(f => File.Exists(Path.Combine(CurrentDir(id), f)));

    private static string[] ExeFiles(EngineId id) => id switch
    {
        EngineId.YtDlp => [Exe("yt-dlp")],
        EngineId.FFmpeg => [Exe("ffmpeg"), Exe("ffprobe")],
        _ => [Exe("deno")],
    };

    private static string AssetName(EngineId id)
    {
        var arm = RuntimeInformation.OSArchitecture == Architecture.Arm64;
        if (Win) return id switch
        {
            EngineId.YtDlp => "yt-dlp.exe",
            EngineId.FFmpeg => arm ? "ffmpeg-master-latest-winarm64-gpl.zip" : "ffmpeg-master-latest-win64-gpl.zip",
            _ => arm ? "deno-aarch64-pc-windows-msvc.zip" : "deno-x86_64-pc-windows-msvc.zip",
        };
        if (OperatingSystem.IsLinux()) return id switch
        {
            EngineId.YtDlp => arm ? "yt-dlp_linux_aarch64" : "yt-dlp_linux",
            // shortcut: Linux FFmpeg builds are .tar.xz, which .NET cannot unpack without a library; a server bot uses the distro's ffmpeg.
            EngineId.FFmpeg => throw new PlatformNotSupportedException("Install ffmpeg from the system package manager on Linux."),
            _ => arm ? "deno-aarch64-unknown-linux-gnu.zip" : "deno-x86_64-unknown-linux-gnu.zip",
        };
        throw new PlatformNotSupportedException();
    }

    public async Task<ReleaseInfo> GetLatestAsync(EngineId id, CancellationToken ct)
    {
        var which = id == EngineId.YtDlp && IsValidTag(YtDlpPinnedTag) ? "tags/" + YtDlpPinnedTag : "latest";
        using var req = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{Repo(id)}/releases/{which}");
        req.Headers.UserAgent.ParseAdd("ZLM-Media-Downloader");
        req.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var res = await http.SendAsync(req, ct).ConfigureAwait(false);
        res.EnsureSuccessStatusCode();
        using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync(ct).ConfigureAwait(false), cancellationToken: ct).ConfigureAwait(false);
        var root = doc.RootElement;
        var want = AssetName(id);
        foreach (var a in root.GetProperty("assets").EnumerateArray())
        {
            if (a.GetProperty("name").GetString() != want) continue;
            var digest = a.TryGetProperty("digest", out var d) ? d.GetString() : null;
            if (digest is null || !digest.StartsWith("sha256:", StringComparison.Ordinal))
                throw new InvalidOperationException($"The release of {want} has no published SHA-256; refusing to install it.");
            var url = a.GetProperty("browser_download_url").GetString() ?? "";
            if (!url.StartsWith($"https://github.com/{Repo(id)}/releases/download/", StringComparison.Ordinal))
                throw new InvalidOperationException($"{want} points outside the official {Repo(id)} releases; refusing to install it.");
            return new ReleaseInfo(root.GetProperty("tag_name").GetString()!, want, url,
                a.GetProperty("size").GetInt64(), digest["sha256:".Length..], a.GetProperty("updated_at").GetDateTimeOffset());
        }
        throw new InvalidOperationException($"{want} not found in the latest {Repo(id)} release.");
    }

    public InstalledEngine? GetInstalled(EngineId id)
    {
        var f = Path.Combine(CurrentDir(id), "release.json");
        if (!IsReady(id) || !File.Exists(f)) return null;
        try { return JsonSerializer.Deserialize<InstalledEngine>(File.ReadAllText(f)); }
        catch (JsonException) { return null; }
    }

    /// <summary>When the copy in use was put here (its record is written with it); null = nothing installed.</summary>
    public DateTimeOffset? InstalledAt(EngineId id) =>
        Path.Combine(CurrentDir(id), "release.json") is var f && File.Exists(f) ? new DateTimeOffset(File.GetLastWriteTimeUtc(f), TimeSpan.Zero) : null;

    public async Task<EngineStatus> GetStatusAsync(EngineId id, bool checkOnline, CancellationToken ct)
    {
        ReleaseInfo? latest = null;
        string? error = null;
        if (checkOnline)
        {
            try { latest = await GetLatestAsync(id, ct).ConfigureAwait(false); }
            catch (Exception e) when (e is HttpRequestException or InvalidOperationException or TaskCanceledException or JsonException) { error = e.Message; }
        }
        if (latest is not null && (IsRejected(id, latest.Sha256) || IsOlder(id, latest))) latest = null; // failed here before, or a step back: wait for the next release
        return new EngineStatus(id, GetInstalled(id), latest, HasPrevious(id), $"github.com/{Repo(id)}", error);
    }

    /// <summary>Download the latest release, verify SHA-256, test-run it, then swap it in and keep the old one for rollback.</summary>
    public async Task<InstalledEngine> InstallAsync(EngineId id, IProgress<double>? progress, CancellationToken ct)
    {
        var rel = await GetLatestAsync(id, ct).ConfigureAwait(false);
        if (IsOlder(id, rel))
            throw new InvalidDataException($"{rel.AssetName} of {rel.Published:yyyy-MM-dd} is older than the one already accepted here; it was not downloaded.");
        var work = Path.Combine(paths.Temp, $"engine-{Name(id)}-{Guid.NewGuid():N}");
        var staging = Path.Combine(work, "staging");
        Directory.CreateDirectory(staging);
        var download = Path.Combine(work, rel.AssetName);
        try
        {
            await DownloadAsync(rel, download, progress, ct).ConfigureAwait(false);
            var actual = await HashAsync(download, ct).ConfigureAwait(false);
            if (!string.Equals(actual, rel.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"{rel.AssetName}: SHA-256 mismatch (expected {rel.Sha256}, got {actual}). The file was discarded.");
            if (id == EngineId.YtDlp) await RequireSignedChecksumAsync(rel, actual, ct).ConfigureAwait(false);

            if (rel.AssetName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                ExtractExes(download, staging, ExeFiles(id));
            else
                File.Copy(download, Path.Combine(staging, ExeFiles(id)[0]));
            if (!OperatingSystem.IsWindows()) foreach (var f in ExeFiles(id)) File.SetUnixFileMode(Path.Combine(staging, f), (UnixFileMode)0b111_101_101);

            if (id == EngineId.Deno && Win && !EngineSignatures.SignedBy(Path.Combine(staging, "deno.exe"), "Deno Land Inc."))
                throw new InvalidDataException("deno.exe does not carry Deno Land Inc.'s valid signature. The file was discarded.");

            await SelfTestAsync(id, staging, ct).ConfigureAwait(false);
            var version = await ReadVersionAsync(id, staging, ct).ConfigureAwait(false);
            if (BuildDate(version) is { } built && BuildDate(Floor(id)?.Version) is { } floor && built < floor)
                throw new InvalidDataException($"{Name(id)} {version} was built before the one already accepted here. The file was discarded.");
            var installed = new InstalledEngine(rel.Tag, rel.AssetName, rel.Sha256, rel.Published, version);
            File.WriteAllText(Path.Combine(staging, "release.json"), JsonSerializer.Serialize(installed));

            var cur = CurrentDir(id);
            var prev = PreviousDir(id);
            Directory.CreateDirectory(Path.GetDirectoryName(cur)!);
            var keep = await WorksAsync(id, cur, ct).ConfigureAwait(false); // a damaged copy must not push out the good previous one
            using var alone = await ExclusiveAsync(ct).ConfigureAwait(false);
            ct = CancellationToken.None; // from here on it is finished, not cut in half
            if (keep)
            {
                if (Directory.Exists(prev)) Directory.Delete(prev, true);
                await MoveAsync(cur, prev, ct).ConfigureAwait(false);
            }
            else if (Directory.Exists(cur)) Directory.Delete(cur, true);
            try { await MoveAsync(staging, cur, ct).ConfigureAwait(false); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Recover(); throw; } // the old one goes back
            Accept(id, installed);
            return installed;
        }
        catch (IOException e)
        {
            throw new IOException($"Could not replace {Name(id)}. Stop running downloads and tools, then try again. ({e.Message})", e);
        }
        finally
        {
            try { Directory.Delete(work, true); } catch (IOException) { } // never leave the archive behind
        }
    }

    /// <summary>
    /// A just-run engine stays locked for a moment (the antivirus scan, PyInstaller's child exiting),
    /// so the folder move is retried for a few seconds before it counts as a real failure.
    /// </summary>
    private static async Task MoveAsync(string from, string to, CancellationToken ct)
    {
        for (var i = 0; ; i++)
        {
            try { Directory.Move(from, to); return; }
            catch (IOException) when (i < 20) { await Task.Delay(500, ct).ConfigureAwait(false); }
            catch (UnauthorizedAccessException) when (i < 20) { await Task.Delay(500, ct).ConfigureAwait(false); }
        }
    }

    /// <summary>
    /// FFmpeg comes from the moving "latest" tag and is checked only against the hash that same release publishes, so a date
    /// is the one guard against being sent back to an older build. yt-dlp (signed, may be pinned) and Deno (signed) are not held to it.
    /// </summary>
    private InstalledEngine? Floor(EngineId id)
    {
        if (id != EngineId.FFmpeg) return null;
        try { if (File.Exists(AcceptedFile(id))) return JsonSerializer.Deserialize<InstalledEngine>(File.ReadAllText(AcceptedFile(id))); }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { }
        return GetInstalled(id); // installed before this record existed
    }

    /// <summary>Published before the newest release accepted here. The same release again (a repair) is not older.</summary>
    private bool IsOlder(EngineId id, ReleaseInfo rel) => Floor(id) is { } f && rel.Published < f.Published;

    private void Accept(EngineId id, InstalledEngine installed)
    {
        if (id != EngineId.FFmpeg || Floor(id) is { } f && f.Published > installed.Published) return;
        try
        {
            var tmp = AcceptedFile(id) + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(installed));
            File.Move(tmp, AcceptedFile(id), true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // the installed copy still counts as the floor
    }

    /// <summary>The build date at the end of an FFmpeg-Builds version ("N-130574-gcd228d5f72-20261222"); null when it has none, which blocks nothing.</summary>
    public static DateOnly? BuildDate(string? version) =>
        version is { Length: >= 8 } v && DateOnly.TryParseExact(v[^8..], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    private bool IsRejected(EngineId id, string sha) =>
        File.Exists(RejectedFile(id)) && string.Equals(File.ReadAllText(RejectedFile(id)).Trim(), sha, StringComparison.OrdinalIgnoreCase);

    /// <summary>yt-dlp's checksum list for this release must carry its makers' signature and name this very file.</summary>
    private async Task RequireSignedChecksumAsync(ReleaseInfo rel, string sha, CancellationToken ct)
    {
        var list = rel.DownloadUrl[..(rel.DownloadUrl.LastIndexOf('/') + 1)] + "SHA2-256SUMS";
        var data = await http.GetByteArrayAsync(list, ct).ConfigureAwait(false);
        var sig = await http.GetByteArrayAsync(list + ".sig", ct).ConfigureAwait(false);
        if (!EngineSignatures.YtDlpSigned(data, sig) || !System.Text.Encoding.UTF8.GetString(data).Split('\n').Any(l => l.Trim() == $"{sha}  {rel.AssetName}"))
            throw new InvalidDataException($"{rel.AssetName}: the yt-dlp signature does not match. The file was discarded.");
    }

    /// <summary>Makes the engine do a small real job without the network; throws when it cannot.</summary>
    public async Task SelfTestAsync(EngineId id, string? dir, CancellationToken ct)
    {
        dir ??= CurrentDir(id);
        var work = Path.Combine(paths.Temp, $"check-{Guid.NewGuid():N}");
        Directory.CreateDirectory(work);
        try
        {
            async Task<string> Run(string exe, params string[] args)
            {
                var (code, output, err) = await ProcessRunner.CaptureAsync(Path.Combine(dir, Exe(exe)), args, ct).ConfigureAwait(false);
                return code == 0 ? output : throw new InvalidDataException($"{exe} failed its self-test (exit {code}): {err.Trim().Split('\n').LastOrDefault()}");
            }
            if (id == EngineId.FFmpeg)
            {
                // what a download needs: H.264, AAC and MP3, merging into MP4, and reading the result
                var file = Path.Combine(work, "t.mp4");
                await Run("ffmpeg", "-v", "error", "-f", "lavfi", "-i", "testsrc=size=128x72:rate=10:duration=0.5", "-f", "lavfi", "-i", "sine=duration=0.5",
                    "-c:v", "libx264", "-pix_fmt", "yuv420p", "-c:a", "aac", "-shortest", file).ConfigureAwait(false);
                await Run("ffmpeg", "-v", "error", "-i", file, "-vn", "-c:a", "libmp3lame", Path.Combine(work, "t.mp3")).ConfigureAwait(false);
                var streams = await Run("ffprobe", "-v", "error", "-show_entries", "stream=codec_name", "-of", "csv=p=0", file).ConfigureAwait(false);
                if (!streams.Contains("h264", StringComparison.Ordinal) || !streams.Contains("aac", StringComparison.Ordinal)) throw new InvalidDataException("ffprobe failed its self-test.");
            }
            else if (id == EngineId.Deno)
            {
                var js = Path.Combine(work, "t.js");
                File.WriteAllText(js, "console.log([6].map(x => x * 7)[0])");
                if ((await Run("deno", "run", "--no-remote", js).ConfigureAwait(false)).Trim() != "42") throw new InvalidDataException("deno failed its self-test.");
            }
            else
            {
                // reads saved media and picks formats with the very options the app uses: an option it no longer knows fails here
                var info = Path.Combine(work, "t.json");
                File.WriteAllText(info, """{"id":"t","title":"t","extractor":"generic","extractor_key":"Generic","webpage_url":"https://example.com/t","formats":[{"format_id":"v","url":"https://example.com/v.mp4","ext":"mp4","vcodec":"avc1.64001f","acodec":"none","height":720,"protocol":"https"},{"format_id":"a","url":"https://example.com/a.m4a","ext":"m4a","vcodec":"none","acodec":"mp4a.40.2","protocol":"https"}]}""");
                var request = new YtDlp.DownloadRequest { Url = "https://example.com/t", OutputDirectory = work, InfoJsonPath = info };
                var args = YtDlp.YtDlpArguments.ForDownload(request, new YtDlp.EngineLocations("", null, null, null, null)).Append("--simulate").Append("--print").Append("format_id");
                if (!(await Run("yt-dlp", [.. args]).ConfigureAwait(false)).Contains("v+a", StringComparison.Ordinal)) throw new InvalidDataException("yt-dlp failed its self-test.");
            }
        }
        finally { try { Directory.Delete(work, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
    }

    /// <summary>The previous yt-dlp, when the current release has not read this site yet: a failure there is checked against it.</summary>
    public string? UnprovenFallback(string host)
    {
        if (!HasPrevious(EngineId.YtDlp)) return null;
        var proven = ProvenFile(EngineId.YtDlp);
        return File.Exists(proven) && File.ReadAllLines(proven).Contains(host) ? null : Path.Combine(PreviousDir(EngineId.YtDlp), Exe("yt-dlp"));
    }

    /// <summary>The current yt-dlp has read this site: from now on a failure there is the site's or the link's.</summary>
    public void MarkProven(string host)
    {
        try
        {
            var f = ProvenFile(EngineId.YtDlp);
            lock (_gate) if (!File.Exists(f) || !File.ReadAllLines(f).Contains(host)) File.AppendAllLines(f, [host]);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // asked again next time
    }

    /// <summary>Puts the previous release back because the current one proved faulty, and remembers not to install that release again.</summary>
    public async Task RejectCurrentAsync(EngineId id, CancellationToken ct)
    {
        using var alone = await ExclusiveAsync(ct).ConfigureAwait(false);
        if (!HasPrevious(id)) return;
        var bad = GetInstalled(id);
        Rollback(id);
        if (bad is not null) File.WriteAllText(RejectedFile(id), bad.Sha256);
        RolledBack?.Invoke(id, bad?.Tag ?? "?");
    }

    private readonly SemaphoreSlim _healing = new(1, 1);
    private readonly Dictionary<EngineId, DateTime> _fetched = [];
    private int _repairs;

    private async Task<bool> WorksAsync(EngineId id, string dir, CancellationToken ct)
    {
        if (!ExeFiles(id).All(f => File.Exists(Path.Combine(dir, f)))) return false;
        try { await SelfTestAsync(id, dir, ct).ConfigureAwait(false); return true; }
        catch (Exception e) when (e is InvalidDataException or System.ComponentModel.Win32Exception) { return false; }
    }

    /// <summary>
    /// After a failure that may be the engine's: each engine that is missing or cannot do its self-test any more is replaced by
    /// its previous copy, or fetched again from its official release. It passed that test when it was installed, so the copy on
    /// the disk is damaged; the release is not blamed. True = something was repaired: worth trying again.
    /// </summary>
    public async Task<bool> HealAsync(CancellationToken ct)
    {
        var before = Volatile.Read(ref _repairs);
        await _healing.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (_repairs != before) return true; // repaired for another link meanwhile
            foreach (var id in Enum.GetValues<EngineId>())
            {
                if (await WorksAsync(id, CurrentDir(id), ct).ConfigureAwait(false)) continue;
                if (await WorksAsync(id, PreviousDir(id), ct).ConfigureAwait(false))
                {
                    using var alone = await ExclusiveAsync(ct).ConfigureAwait(false);
                    if (Directory.Exists(CurrentDir(id))) Directory.Delete(CurrentDir(id), true);
                    await MoveAsync(PreviousDir(id), CurrentDir(id), CancellationToken.None).ConfigureAwait(false);
                    Repaired?.Invoke(id, "previous copy");
                }
                else
                {
                    // something that damages it every time (a full disk, an antivirus) must not cause a download per link
                    if (!MayInstall() || _fetched.GetValueOrDefault(id) > DateTime.UtcNow.AddMinutes(-30)) continue;
                    _fetched[id] = DateTime.UtcNow;
                    var fresh = await InstallAsync(id, null, ct).ConfigureAwait(false);
                    Repaired?.Invoke(id, fresh.Tag);
                }
                _repairs++;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or HttpRequestException or InvalidDataException or InvalidOperationException or JsonException) { } // the original failure is the one shown
        finally { _healing.Release(); }
        return _repairs != before;
    }

    public void Rollback(EngineId id)
    {
        var cur = CurrentDir(id);
        var prev = PreviousDir(id);
        if (!Directory.Exists(prev)) throw new InvalidOperationException("There is no previous version to roll back to.");
        var swap = cur + ".swap";
        if (Directory.Exists(cur)) MoveAsync(cur, swap, CancellationToken.None).GetAwaiter().GetResult();
        MoveAsync(prev, cur, CancellationToken.None).GetAwaiter().GetResult();
        if (Directory.Exists(swap)) MoveAsync(swap, prev, CancellationToken.None).GetAwaiter().GetResult();
    }

    public async Task<string> ReadVersionAsync(EngineId id, string? dir, CancellationToken ct)
    {
        var exe = Path.Combine(dir ?? CurrentDir(id), ExeFiles(id)[0]);
        var args = id == EngineId.FFmpeg ? new[] { "-hide_banner", "-version" } : new[] { "--version" };
        var (code, output, err) = await ProcessRunner.CaptureAsync(exe, args, ct).ConfigureAwait(false);
        if (code != 0) throw new InvalidDataException($"{Name(id)} did not start (exit {code}): {err.Trim()}");
        var first = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? "";
        return id switch
        {
            EngineId.FFmpeg => first.Replace("ffmpeg version ", "", StringComparison.Ordinal).Split(' ')[0],
            EngineId.Deno => first.Replace("deno ", "", StringComparison.Ordinal).Split(' ')[0],
            _ => first,
        };
    }

    private async Task DownloadAsync(ReleaseInfo rel, string target, IProgress<double>? progress, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, rel.DownloadUrl);
        req.Headers.UserAgent.ParseAdd("ZLM-Media-Downloader");
        using var res = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        res.EnsureSuccessStatusCode();
        await using var src = await res.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        await using var dst = File.Create(target);
        var buf = new byte[1 << 16];
        long done = 0;
        int n;
        using var stalled = CancellationTokenSource.CreateLinkedTokenSource(ct);
        while (true)
        {
            stalled.CancelAfter(TimeSpan.FromSeconds(60)); // a dead connection must end the update, not hold it for ever
            try { n = await src.ReadAsync(buf, stalled.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new HttpRequestException("The connection stopped."); }
            if (n == 0) break;
            await dst.WriteAsync(buf.AsMemory(0, n), ct).ConfigureAwait(false);
            done += n;
            progress?.Report(rel.Size > 0 ? Math.Min(1, (double)done / rel.Size) : 0);
        }
    }

    public static async Task<string> HashAsync(string file, CancellationToken ct)
    {
        await using var s = File.OpenRead(file);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(s, ct).ConfigureAwait(false));
    }

    private static void ExtractExes(string zip, string dir, string[] names)
    {
        using var z = ZipFile.OpenRead(zip);
        foreach (var name in names)
        {
            var entry = z.Entries.FirstOrDefault(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidDataException($"{name} is missing from {Path.GetFileName(zip)}.");
            entry.ExtractToFile(Path.Combine(dir, name), overwrite: true); // entry.Name only: no path traversal
        }
    }
}
