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
    public bool UpdateAvailable => Installed is not null && Latest is not null && !string.Equals(Installed.Sha256, Latest.Sha256, StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Installs, updates, verifies and rolls back the engines, from their official GitHub releases only.
/// Each file is checked against the SHA-256 digest GitHub publishes for the release asset before it is used.
/// Layout: engines/&lt;name&gt;/current and engines/&lt;name&gt;/previous (one step of rollback).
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

    public async Task<EngineStatus> GetStatusAsync(EngineId id, bool checkOnline, CancellationToken ct)
    {
        ReleaseInfo? latest = null;
        string? error = null;
        if (checkOnline)
        {
            try { latest = await GetLatestAsync(id, ct).ConfigureAwait(false); }
            catch (Exception e) when (e is HttpRequestException or InvalidOperationException or TaskCanceledException or JsonException) { error = e.Message; }
        }
        return new EngineStatus(id, GetInstalled(id), latest, Directory.Exists(PreviousDir(id)), $"github.com/{Repo(id)}", error);
    }

    /// <summary>Download the latest release, verify SHA-256, test-run it, then swap it in and keep the old one for rollback.</summary>
    public async Task<InstalledEngine> InstallAsync(EngineId id, IProgress<double>? progress, CancellationToken ct)
    {
        var rel = await GetLatestAsync(id, ct).ConfigureAwait(false);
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

            if (rel.AssetName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                ExtractExes(download, staging, ExeFiles(id));
            else
                File.Copy(download, Path.Combine(staging, ExeFiles(id)[0]));
            if (!OperatingSystem.IsWindows()) foreach (var f in ExeFiles(id)) File.SetUnixFileMode(Path.Combine(staging, f), (UnixFileMode)0b111_101_101);

            var version = await ReadVersionAsync(id, staging, ct).ConfigureAwait(false);
            var installed = new InstalledEngine(rel.Tag, rel.AssetName, rel.Sha256, rel.Published, version);
            File.WriteAllText(Path.Combine(staging, "release.json"), JsonSerializer.Serialize(installed));

            var cur = CurrentDir(id);
            var prev = PreviousDir(id);
            Directory.CreateDirectory(Path.GetDirectoryName(cur)!);
            if (Directory.Exists(cur))
            {
                if (Directory.Exists(prev)) Directory.Delete(prev, true);
                await MoveAsync(cur, prev, ct).ConfigureAwait(false);
            }
            await MoveAsync(staging, cur, ct).ConfigureAwait(false);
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
        while ((n = await src.ReadAsync(buf, ct).ConfigureAwait(false)) > 0)
        {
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
