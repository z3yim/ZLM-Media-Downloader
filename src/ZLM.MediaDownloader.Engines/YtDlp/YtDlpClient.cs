using ZLM.MediaDownloader.Engines.Audio;
using ZLM.MediaDownloader.Engines.FFmpeg;
using ZLM.MediaDownloader.Engines.Engines;
using ZLM.MediaDownloader.Engines.Processes;

namespace ZLM.MediaDownloader.Engines.YtDlp;

public sealed record StageInfo(string Status, string PostProcessor)
{
    /// <summary>With <see cref="YtDlpClient.InfoStatus"/>: PostProcessor holds the thumbnail URL.</summary>
    public string? Title { get; init; }
}

public sealed record DownloadOutcome(int ExitCode, IReadOnlyList<string> Files, ErrorCode Error, string? ErrorText, bool Skipped = false)
{
    /// <summary>It stopped while the cover picture was put into the file; the video or sound itself is complete.</summary>
    public bool AtCover { get; init; }
    /// <summary>Saved, but the tags that were to be removed from the sound could not be; the file itself is as it was.</summary>
    public bool NotCleaned { get; init; }
    /// <summary>A set that was not saved whole: the items that are missing.</summary>
    public IReadOnlyList<DownloadRequest>? Left { get; init; }
    public bool Success => ExitCode == 0 && Error == ErrorCode.None;
}

public sealed class AnalyzeException(ErrorCode code, string message) : Exception(message)
{
    public ErrorCode Code { get; } = code;
}

/// <summary>Talks to yt-dlp. UI-free: progress and log lines come out as callbacks.</summary>
public sealed class YtDlpClient(EngineManager engines, AppPaths paths, HttpClient? http = null) : IMediaEngine
{
    public string Name => "yt-dlp";
    public bool CanRead(string url) => engines.IsReady(EngineId.YtDlp);

    public EngineLocations Locations => new(engines.YtDlpPath,
        engines.IsReady(EngineId.FFmpeg) ? engines.CurrentDir(EngineId.FFmpeg) : null,
        engines.IsReady(EngineId.Deno) ? engines.DenoPath : null,
        Path.Combine(paths.Cache, "yt-dlp"), Path.Combine(paths.Temp, "downloads"));

    public const string InfoStatus = "info";

    public async Task<MediaInfo> AnalyzeAsync(string url, CancellationToken ct, string? proxy = null, int? ip = null, string? cookiesFromBrowser = null)
    {
        try { return await AnalyzeOnceAsync(url, ct, proxy, ip, cookiesFromBrowser).ConfigureAwait(false); }
        catch (AnalyzeException e) when (e.Code == ErrorCode.EngineMissing || ErrorClassifier.MayBeEngineFault(e.Code))
        {
            if (!await engines.HealAsync(ct).ConfigureAwait(false) && e.Code != ErrorCode.EngineBroken) throw; // one that crashed gets a second chance
        }
        return await AnalyzeOnceAsync(url, ct, proxy, ip, cookiesFromBrowser).ConfigureAwait(false);
    }

    private async Task<MediaInfo> AnalyzeOnceAsync(string url, CancellationToken ct, string? proxy, int? ip, string? cookiesFromBrowser)
    {
        using var use = await engines.UseAsync(ct).ConfigureAwait(false); // no engine is replaced meanwhile
        RequireEngine();
        var host = new Uri(url).Host;
        var (info, error, text) = await ReadAsync(engines.YtDlpPath).ConfigureAwait(false);
        if (info is not null) { engines.MarkProven(host); return info; }
        if (ErrorClassifier.MayBeEngineFault(error) && engines.UnprovenFallback(host) is { } previous
            && (await ReadAsync(previous).ConfigureAwait(false)).Info is { } good)
        {
            _ = engines.RejectCurrentAsync(EngineId.YtDlp, CancellationToken.None); // proven on this very link; swapped once nothing uses the engines
            return good;
        }
        throw new AnalyzeException(error, text); // the site's answer (a bot check too) is shown at once: asking again by itself only made the user wait

        async Task<(MediaInfo? Info, ErrorCode Error, string Text)> ReadAsync(string exe)
        {
            try
            {
                var (code, output, err) = await ProcessRunner.CaptureAsync(exe, YtDlpArguments.ForAnalyze(url, Locations, proxy, ip, cookiesFromBrowser), ct).ConfigureAwait(false);
                if (code == 0 && !string.IsNullOrWhiteSpace(output))
                {
                    var info = MediaInfo.Parse(output);
                    if (info is { Extractor: "Instagram", Formats.Count: 0, IsPhoto: false, IsPlaylist: false, Items.Count: 0 }) return (null, ErrorCode.FormatMissing, "No video formats found");
                    return (info with { Json = info.Json ?? output, CookiesFrom = cookiesFromBrowser, Items = [.. info.Items.Select(i => i with { CookiesFrom = cookiesFromBrowser })] }, ErrorCode.None, "");
                }
                var lines = err.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                return (null, ErrorClassifier.Classify(lines), ErrorClassifier.LastErrorLine(lines) ?? lines.LastOrDefault() ?? $"yt-dlp exited with {code}");
            }
            catch (System.ComponentModel.Win32Exception e) { return (null, ErrorCode.EngineBroken, e.Message); } // blocked or damaged program
            catch (System.Text.Json.JsonException e) { return (null, ErrorCode.Unknown, e.Message); }
        }
    }

    /// <summary>The analysis' JSON is good for this long; its stream links are read again after that.</summary>
    private static readonly TimeSpan InfoMaxAge = TimeSpan.FromMinutes(30);

    public async Task<DownloadOutcome> DownloadAsync(DownloadRequest request, IProgress<DownloadProgress>? progress, Action<StageInfo>? stage,
        Action<string>? log, CancellationToken ct)
    {
        if (!engines.IsReady(EngineId.YtDlp) || !engines.IsReady(EngineId.FFmpeg)) await engines.HealAsync(ct).ConfigureAwait(false);
        using var work = WorkFolder.Take(Locations.TempDirectory!, request);
        var outcome = await TryAsync().ConfigureAwait(false);
        if (outcome.Error is not (ErrorCode.ProcessingFailed or ErrorCode.EngineBroken or ErrorCode.EngineMissing)) return outcome;
        if (!await engines.HealAsync(ct).ConfigureAwait(false) && outcome.Error != ErrorCode.EngineBroken) return outcome;
        // yt-dlp also crashes on a saved analysis that was damaged on disk: read the link itself, now and on every later retry
        if (outcome.Error == ErrorCode.EngineBroken && request.InfoJsonPath is { } saved) { TryDelete(saved); request = request with { InfoJsonPath = null }; }
        log?.Invoke("[ZLM] An engine stopped working. Trying again…");
        return await TryAsync().ConfigureAwait(false);

        async Task<DownloadOutcome> TryAsync()
        {
            using var use = await engines.UseAsync(ct).ConfigureAwait(false); // no engine is replaced meanwhile
            try { return await DownloadTriesAsync(request, work, progress, stage, log, ct).ConfigureAwait(false); }
            catch (AnalyzeException e) { return new DownloadOutcome(-1, [], e.Code, e.Message); }
            catch (System.ComponentModel.Win32Exception e) { return new DownloadOutcome(-1, [], ErrorCode.EngineBroken, e.Message); } // blocked or damaged program
        }
    }

    private async Task<DownloadOutcome> DownloadTriesAsync(DownloadRequest request, WorkFolder work, IProgress<DownloadProgress>? progress, Action<StageInfo>? stage,
        Action<string>? log, CancellationToken ct)
    {
        if (request.InfoJsonPath is { } old && File.Exists(old) && DateTime.UtcNow - File.GetLastWriteTimeUtc(old) > InfoMaxAge) TryDelete(old);
        var outcome = await DownloadOnceAsync(request, work, progress, stage, log, ct).ConfigureAwait(false);
        if (StreamRefused(outcome.Error) && request.InfoJsonPath is { } info && File.Exists(info))
        {
            // the saved stream links may have expired or been refused: read the site again, once (a dropped connection
            // is not that: the queue retries it with the same, still valid, links)
            log?.Invoke("[ZLM] Starting again from the link itself…");
            TryDelete(info);
            request = request with { InfoJsonPath = null };
            outcome = await DownloadOnceAsync(request, work, progress, stage, log, ct).ConfigureAwait(false);
        }
        if (outcome.AtCover && outcome.Error == ErrorCode.ProcessingFailed) // cut short on its way: fetched again
            outcome = await DownloadOnceAsync(request, work, progress, stage, log, ct).ConfigureAwait(false);
        if (outcome.AtCover && outcome.Error == ErrorCode.ProcessingFailed)
        {
            log?.Invoke("[ZLM] The cover picture cannot be used; saving the file without it…"); // the picture must not cost the user the video
            outcome = await DownloadOnceAsync(request with { EmbedThumbnail = false }, work, progress, stage, log, ct).ConfigureAwait(false);
        }
        if (outcome.Success && request.InfoJsonPath is { } used) TryDelete(used); // after a failure, a retry starts from it
        // YouTube serves its thumbnails as plain public images: no bot check there
        if (outcome.Error == ErrorCode.BotCheck && request.Kind == DownloadKind.Thumbnail && http is not null && YouTubeId(request.Url) is { } id
            && await YouTubeThumbnailAsync(id, work, request.OutputDirectory, log, ct).ConfigureAwait(false) is { } file)
            return new DownloadOutcome(0, [file], ErrorCode.None, null);
        return outcome;
    }

    /// <summary>Errors that reading the site again can cure; a full disk or a failed merge is not one of them.</summary>
    private static bool StreamRefused(ErrorCode c) => c is ErrorCode.Expired or ErrorCode.FormatMissing or ErrorCode.SiteChanged or ErrorCode.Unknown
        or ErrorCode.Unavailable or ErrorCode.BotCheck or ErrorCode.LoginRequired or ErrorCode.RateLimited or ErrorCode.GeoBlocked or ErrorCode.Private;

    /// <summary>The 11-character video id of a YouTube watch, short, embed, live or youtu.be link.</summary>
    public static string? YouTubeId(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u)) return null;
        var host = u.Host.ToLowerInvariant();
        if (!(host is "youtu.be" or "youtube.com" or "youtube-nocookie.com" || host.EndsWith(".youtube.com", StringComparison.Ordinal) || host.EndsWith(".youtube-nocookie.com", StringComparison.Ordinal))) return null;
        var m = System.Text.RegularExpressions.Regex.Match(url, @"(?:[?&]v=|youtu\.be/|/shorts/|/embed/|/live/)([A-Za-z0-9_-]{11})(?![A-Za-z0-9_-])");
        return m.Success ? m.Groups[1].Value : null;
    }

    private async Task<string?> YouTubeThumbnailAsync(string id, WorkFolder work, string folder, Action<string>? log, CancellationToken ct)
    {
        foreach (var name in new[] { "maxresdefault", "sddefault", "hqdefault" })
        {
            using var res = await http!.GetAsync($"https://i.ytimg.com/vi/{id}/{name}.jpg", ct).ConfigureAwait(false);
            if (!res.IsSuccessStatusCode) continue;
            var bytes = await res.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
            var file = Path.Combine(work.Finished, $"YouTube thumbnail [{id}].jpg");
            await File.WriteAllBytesAsync(file, bytes, ct).ConfigureAwait(false);
            file = work.Deliver([file], folder)[0];
            log?.Invoke($"[ZLM] Saved the thumbnail straight from YouTube's image server: {file}");
            return file;
        }
        return null;
    }

    private async Task<DownloadOutcome> DownloadOnceAsync(DownloadRequest request, WorkFolder work, IProgress<DownloadProgress>? progress, Action<StageInfo>? stage,
        Action<string>? log, CancellationToken ct)
    {
        RequireEngine();
        Directory.CreateDirectory(request.OutputDirectory);
        var args = YtDlpArguments.ForDownload(request with { OutputDirectory = work.Finished }, Locations with { TempDirectory = work.Parts });
        log?.Invoke("> yt-dlp " + string.Join(' ', YtDlpArguments.Redact(args).Select(a => a.Contains(' ') ? $"\"{a}\"" : a)));
        var files = new List<string>();
        var errLines = new List<string>();
        var skipped = false;
        var written = new List<string>();
        string? name = null, lastStep = null;
        void OnLine(string line, bool isErr)
        {
            if (YtDlpProgressParser.TryParse(line, out var p)) { progress?.Report(p); return; }
            if (line.StartsWith(YtDlpArguments.StagePrefix, StringComparison.Ordinal))
            {
                var f = line[YtDlpArguments.StagePrefix.Length..].Split('|');
                if (f.Length == 2) { lastStep = f[1]; stage?.Invoke(new StageInfo(f[0], f[1])); }
                return;
            }
            if (line.StartsWith(YtDlpArguments.NamePrefix, StringComparison.Ordinal)) { name = line[YtDlpArguments.NamePrefix.Length..].Trim(); return; }
            if (line.StartsWith(YtDlpArguments.FormatPrefix, StringComparison.Ordinal))
            {
                // title and thumbnail for downloads that were queued without analysis (batch, clipboard, playlist items)
                var f = line[YtDlpArguments.FormatPrefix.Length..].Split('|', 2);
                if (f.Length == 2) stage?.Invoke(new StageInfo(InfoStatus, f[0] == "NA" ? "" : f[0]) { Title = f[1] == "NA" ? null : f[1] });
                return;
            }
            if (line.StartsWith(YtDlpArguments.FilePrefix, StringComparison.Ordinal))
            {
                // the path is reported by yt-dlp from site-controlled data: accept only files inside this download's own folder, never UNC
                var fp = line[YtDlpArguments.FilePrefix.Length..].Trim();
                if (!fp.StartsWith(@"\\", StringComparison.Ordinal) && Path.IsPathRooted(fp) && AppPaths.IsInside(fp, work.Finished)) files.Add(Path.GetFullPath(fp));
                return;
            }
            // subtitle / thumbnail-only runs skip the video, so after_move never prints: take the paths yt-dlp reports writing
            if (request.Kind is DownloadKind.Subtitles or DownloadKind.Thumbnail && WrittenFile(line) is { } w) written.Add(Path.IsPathRooted(w) ? w : Path.Combine(work.Finished, w));
            if (line.Contains("has already been downloaded", StringComparison.Ordinal) || line.Contains("is not in range", StringComparison.Ordinal)
                || line.Contains("does not pass filter", StringComparison.Ordinal)) skipped = true;
            if (isErr) lock (errLines) AddError(errLines, line);
            log?.Invoke(line);
        }
        var code = -1;
        try { code = await ProcessRunner.RunAsync(engines.YtDlpPath, args, l => OnLine(l, false), l => OnLine(l, true), ct).ConfigureAwait(false); }
        finally { if (code != 0 && name is not null) DropCover(name, work); }

        if (code != 0) return new DownloadOutcome(code, files, ErrorClassifier.Classify(errLines), ErrorClassifier.LastErrorLine(errLines)) { AtCover = lastStep is "EmbedThumbnail" or "ThumbnailsConvertor" };
        if (request.Kind is DownloadKind.Subtitles or DownloadKind.Thumbnail)
        {
            // a converter may have changed the extension (vtt -> srt, webp -> jpg)
            var found = written.Select(f => new[] { f }.Concat(new[] { "srt", "vtt", "ass", "jpg", "png" }.Select(e => Path.ChangeExtension(f, e))).FirstOrDefault(File.Exists))
                .OfType<string>().Distinct().ToList();
            return found.Count > 0 ? Delivered(found)
                : new DownloadOutcome(0, [], ErrorCode.Unavailable, request.Kind == DownloadKind.Subtitles ? "No subtitles in the requested languages." : "No thumbnail was found.");
        }
        // "Complete" only when the file is really on disk.
        var existing = files.Where(File.Exists).ToList();
        if (existing.Count > 0 && request.Compatible && request.Kind == DownloadKind.VideoAudio)
        {
            try
            {
                for (var i = 0; i < existing.Count; i++)
                    existing[i] = await Compatibility.EnsureAsync(engines.FfmpegPath, engines.FfprobePath, existing[i], work.Parts,
                        () => stage?.Invoke(new StageInfo("started", CompatibilityStage)), log, ct).ConfigureAwait(false);
            }
            catch (InvalidOperationException e) { return new DownloadOutcome(1, existing, e.Message.Contains(Compatibility.DiskFull) ? ErrorCode.DiskFull : ErrorCode.ProcessingFailed, e.Message); }
        }
        if (existing.Count > 0 && request.CleanAudio && request.Kind == DownloadKind.AudioOnly)
        {
            stage?.Invoke(new StageInfo("started", CleaningStage));
            var all = await Task.Run(() => existing.Count(f => Cleaned(f, work.Parts, log, ct)) == existing.Count, ct).ConfigureAwait(false);
            return Delivered(existing) with { NotCleaned = !all };
        }
        if (existing.Count > 0) return Delivered(existing);
        return skipped ? new DownloadOutcome(0, [], ErrorCode.None, null, Skipped: true)
            : new DownloadOutcome(0, files, ErrorCode.FileMissing, "yt-dlp finished but the output file was not found.");

        DownloadOutcome Delivered(List<string> done)
        {
            try
            {
                var at = work.Deliver(done, request.OutputDirectory);
                work.Clear();
                return new DownloadOutcome(0, at, ErrorCode.None, null);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) // the finished file stays in the work folder: a retry only has to move it
            {
                log?.Invoke("[ZLM] " + e.Message);
                return new DownloadOutcome(1, [], (e.HResult & 0xFFFF) is 0x70 or 0x27 ? ErrorCode.DiskFull : ErrorCode.SaveDenied, e.Message);
            }
        }
    }

    /// <summary>Still in the download's own folder. A file that cannot be cleaned stays as it is: the sound must not be lost over its tags.</summary>
    private static bool Cleaned(string file, string temp, Action<string>? log, CancellationToken ct)
    {
        try
        {
            var r = Mp3Zero.Clean(file, temp, ct);
            log?.Invoke($"[ZLM] MP3zero: {r.Format}, {r.Removed} bytes of tags and pictures removed, sound unchanged (sha256 {r.Audio[..16]}…)");
            return true;
        }
        catch (Exception e) when (e is not OperationCanceledException) // whatever a damaged or unknown file leads to
        {
            log?.Invoke("[ZLM] MP3zero could not clean the file: " + e.Message);
            return false;
        }
    }

    /// <summary>
    /// yt-dlp writes a lost connection as "ERROR: \r[download] Got error: …", which arrives as two lines: put together again,
    /// otherwise the cause is lost and the download is not continued by itself.
    /// </summary>
    public static void AddError(List<string> lines, string line)
    {
        if (lines.Count > 0 && lines[^1].TrimEnd() == "ERROR:") lines[^1] = "ERROR: " + line.TrimStart();
        else lines.Add(line);
    }

    /// <summary>yt-dlp keeps a cover picture cut short by a lost connection and takes it for a whole one next time: after a failure it is fetched again.</summary>
    private static void DropCover(string target, WorkFolder work)
    {
        if (!AppPaths.IsInside(target, work.Finished)) return;
        var part = Path.Combine(work.Parts, Path.GetRelativePath(work.Finished, target));
        if (!AppPaths.IsInside(part, work.Parts)) return;
        foreach (var ext in new[] { "jpg", "jpeg", "png", "webp", "image" }) TryDelete(Path.ChangeExtension(part, ext));
    }

    /// <summary>Stage name while a file is converted to H.264/AAC for maximum compatibility.</summary>
    public const string CompatibilityStage = "Compatibility";
    public const string CleaningStage = "Mp3Zero";

    private static void TryDelete(string file)
    {
        try { File.Delete(file); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // the temp folder is emptied at exit
    }

    private void RequireEngine()
    {
        if (!engines.IsReady(EngineId.YtDlp)) throw new AnalyzeException(ErrorCode.EngineMissing, "yt-dlp is not installed.");
    }

    private static string? WrittenFile(string line)
    {
        const string marker = " to: ";
        if (!line.StartsWith("[info] Writing video subtitles", StringComparison.Ordinal) && !line.StartsWith("[info] Writing video thumbnail", StringComparison.Ordinal)) return null;
        var i = line.IndexOf(marker, StringComparison.Ordinal);
        return i < 0 ? null : line[(i + marker.Length)..].Trim();
    }
}
