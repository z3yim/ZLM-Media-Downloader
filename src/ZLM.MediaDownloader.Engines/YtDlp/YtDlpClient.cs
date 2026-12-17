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
    public bool Success => ExitCode == 0 && Error == ErrorCode.None;
}

public sealed class AnalyzeException(ErrorCode code, string message) : Exception(message)
{
    public ErrorCode Code { get; } = code;
}

/// <summary>Talks to yt-dlp. UI-free: progress and log lines come out as callbacks.</summary>
public sealed class YtDlpClient(EngineManager engines, AppPaths paths, HttpClient? http = null)
{
    public EngineLocations Locations => new(engines.YtDlpPath,
        engines.IsReady(EngineId.FFmpeg) ? engines.CurrentDir(EngineId.FFmpeg) : null,
        engines.IsReady(EngineId.Deno) ? engines.DenoPath : null,
        Path.Combine(paths.Cache, "yt-dlp"), Path.Combine(paths.Temp, "downloads"));

    /// <summary>YouTube's "confirm you're not a bot" comes and goes per request on a busy IP: one retry after this pause.</summary>
    public const string InfoStatus = "info";
    public static TimeSpan BotCheckRetryDelay { get; set; } = TimeSpan.FromSeconds(8);

    public async Task<MediaInfo> AnalyzeAsync(string url, CancellationToken ct, string? proxy = null, int? ip = null, string? cookiesFromBrowser = null)
    {
        RequireEngine();
        for (var attempt = 0; ; attempt++)
        {
            var (code, output, err) = await ProcessRunner.CaptureAsync(engines.YtDlpPath, YtDlpArguments.ForAnalyze(url, Locations, proxy, ip, cookiesFromBrowser), ct).ConfigureAwait(false);
            if (code == 0 && !string.IsNullOrWhiteSpace(output)) return MediaInfo.Parse(output) with { Json = output, WithCookies = cookiesFromBrowser is not null };
            var errLines = err.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var error = ErrorClassifier.Classify(errLines);
            if (error == ErrorCode.BotCheck && attempt == 0) { await Task.Delay(BotCheckRetryDelay, ct).ConfigureAwait(false); continue; }
            throw new AnalyzeException(error, ErrorClassifier.LastErrorLine(errLines) ?? $"yt-dlp exited with {code}");
        }
    }

    public async Task<DownloadOutcome> DownloadAsync(DownloadRequest request, IProgress<DownloadProgress>? progress, Action<StageInfo>? stage,
        Action<string>? log, CancellationToken ct)
    {
        var outcome = await DownloadOnceAsync(request, progress, stage, log, ct).ConfigureAwait(false);
        if (!outcome.Success && !outcome.Skipped && !ErrorClassifier.IsTransient(outcome.Error) && request.InfoJsonPath is { } info && File.Exists(info))
        {
            // the saved stream links may have expired or been refused: read the site again, once (a dropped connection
            // is not that: the queue retries it with the same, still valid, links)
            log?.Invoke("[ZLM] Starting again from the link itself…");
            TryDelete(info);
            request = request with { InfoJsonPath = null };
            outcome = await DownloadOnceAsync(request, progress, stage, log, ct).ConfigureAwait(false);
        }
        if (outcome.Success && request.InfoJsonPath is { } used) TryDelete(used); // after a dropped connection the queue retries from it
        if (outcome.Error != ErrorCode.BotCheck) return outcome;
        log?.Invoke($"[ZLM] The site asked for a bot check; trying once more in {BotCheckRetryDelay.TotalSeconds:0} s…");
        await Task.Delay(BotCheckRetryDelay, ct).ConfigureAwait(false);
        outcome = await DownloadOnceAsync(request, progress, stage, log, ct).ConfigureAwait(false);
        // YouTube serves its thumbnails as plain public images: no bot check there
        if (outcome.Error == ErrorCode.BotCheck && request.Kind == DownloadKind.Thumbnail && http is not null && YouTubeId(request.Url) is { } id
            && await YouTubeThumbnailAsync(id, request.OutputDirectory, log, ct).ConfigureAwait(false) is { } file)
            return new DownloadOutcome(0, [file], ErrorCode.None, null);
        return outcome;
    }

    /// <summary>The 11-character video id of a YouTube watch, short, embed, live or youtu.be link.</summary>
    public static string? YouTubeId(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u)) return null;
        var host = u.Host.ToLowerInvariant();
        if (!(host is "youtu.be" or "youtube.com" || host.EndsWith(".youtube.com", StringComparison.Ordinal))) return null;
        var m = System.Text.RegularExpressions.Regex.Match(url, @"(?:[?&]v=|youtu\.be/|/shorts/|/embed/|/live/)([A-Za-z0-9_-]{11})(?![A-Za-z0-9_-])");
        return m.Success ? m.Groups[1].Value : null;
    }

    private async Task<string?> YouTubeThumbnailAsync(string id, string folder, Action<string>? log, CancellationToken ct)
    {
        foreach (var name in new[] { "maxresdefault", "sddefault", "hqdefault" })
        {
            using var res = await http!.GetAsync($"https://i.ytimg.com/vi/{id}/{name}.jpg", ct).ConfigureAwait(false);
            if (!res.IsSuccessStatusCode) continue;
            var bytes = await res.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
            var file = Path.Combine(folder, $"YouTube thumbnail [{id}].jpg");
            await File.WriteAllBytesAsync(file, bytes, ct).ConfigureAwait(false);
            log?.Invoke($"[ZLM] Saved the thumbnail straight from YouTube's image server: {file}");
            return file;
        }
        return null;
    }

    private async Task<DownloadOutcome> DownloadOnceAsync(DownloadRequest request, IProgress<DownloadProgress>? progress, Action<StageInfo>? stage,
        Action<string>? log, CancellationToken ct)
    {
        RequireEngine();
        Directory.CreateDirectory(request.OutputDirectory);
        var args = YtDlpArguments.ForDownload(request, Locations);
        log?.Invoke("> yt-dlp " + string.Join(' ', YtDlpArguments.Redact(args).Select(a => a.Contains(' ') ? $"\"{a}\"" : a)));
        var files = new List<string>();
        var errLines = new List<string>();
        var skipped = false;
        var written = new List<string>();
        void OnLine(string line, bool isErr)
        {
            if (YtDlpProgressParser.TryParse(line, out var p)) { progress?.Report(p); return; }
            if (line.StartsWith(YtDlpArguments.StagePrefix, StringComparison.Ordinal))
            {
                var f = line[YtDlpArguments.StagePrefix.Length..].Split('|');
                if (f.Length == 2) stage?.Invoke(new StageInfo(f[0], f[1]));
                return;
            }
            if (line.StartsWith(YtDlpArguments.FormatPrefix, StringComparison.Ordinal))
            {
                // title and thumbnail for downloads that were queued without analysis (batch, clipboard, playlist items)
                var f = line[YtDlpArguments.FormatPrefix.Length..].Split('|', 2);
                if (f.Length == 2) stage?.Invoke(new StageInfo(InfoStatus, f[0] == "NA" ? "" : f[0]) { Title = f[1] == "NA" ? null : f[1] });
                return;
            }
            if (line.StartsWith(YtDlpArguments.FilePrefix, StringComparison.Ordinal))
            {
                // the path is reported by yt-dlp from site-controlled data: accept only files inside the chosen output folder, never UNC
                var fp = line[YtDlpArguments.FilePrefix.Length..].Trim();
                if (!fp.StartsWith(@"\\", StringComparison.Ordinal) && Path.IsPathRooted(fp) && AppPaths.IsInside(fp, request.OutputDirectory)) files.Add(fp);
                return;
            }
            // subtitle / thumbnail-only runs skip the video, so after_move never prints: take the paths yt-dlp reports writing
            if (request.Kind is DownloadKind.Subtitles or DownloadKind.Thumbnail && WrittenFile(line) is { } w) written.Add(Path.IsPathRooted(w) ? w : Path.Combine(request.OutputDirectory, w));
            if (line.Contains("has already been downloaded", StringComparison.Ordinal) || line.Contains("is not in range", StringComparison.Ordinal)
                || line.Contains("does not pass filter", StringComparison.Ordinal)) skipped = true;
            if (isErr) lock (errLines) errLines.Add(line);
            log?.Invoke(line);
        }
        var code = await ProcessRunner.RunAsync(engines.YtDlpPath, args, l => OnLine(l, false), l => OnLine(l, true), ct).ConfigureAwait(false);

        if (code != 0) return new DownloadOutcome(code, files, ErrorClassifier.Classify(errLines), ErrorClassifier.LastErrorLine(errLines));
        if (request.Kind is DownloadKind.Subtitles or DownloadKind.Thumbnail)
        {
            // a converter may have changed the extension (vtt -> srt, webp -> jpg)
            var found = written.Select(f => new[] { f }.Concat(new[] { "srt", "vtt", "ass", "jpg", "png" }.Select(e => Path.ChangeExtension(f, e))).FirstOrDefault(File.Exists))
                .OfType<string>().Distinct().ToList();
            return found.Count > 0 ? new DownloadOutcome(0, found, ErrorCode.None, null)
                : new DownloadOutcome(0, [], ErrorCode.Unavailable, request.Kind == DownloadKind.Subtitles ? "No subtitles in the requested languages." : "No thumbnail was found.");
        }
        // "Complete" only when the file is really on disk.
        var existing = files.Where(File.Exists).ToList();
        if (existing.Count > 0 && request.Compatible && request.Kind == DownloadKind.VideoAudio)
        {
            try
            {
                for (var i = 0; i < existing.Count; i++)
                    existing[i] = await Compatibility.EnsureAsync(engines.FfmpegPath, engines.FfprobePath, existing[i], Locations.TempDirectory ?? Path.GetTempPath(),
                        () => stage?.Invoke(new StageInfo("started", CompatibilityStage)), log, ct).ConfigureAwait(false);
            }
            catch (InvalidOperationException e) { return new DownloadOutcome(1, existing, ErrorCode.Unknown, e.Message); }
        }
        if (existing.Count > 0) return new DownloadOutcome(0, existing, ErrorCode.None, null);
        return skipped ? new DownloadOutcome(0, [], ErrorCode.None, null, Skipped: true)
            : new DownloadOutcome(0, files, ErrorCode.FileMissing, "yt-dlp finished but the output file was not found.");
    }

    /// <summary>Stage name while a file is converted to H.264/AAC for maximum compatibility.</summary>
    public const string CompatibilityStage = "Compatibility";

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
