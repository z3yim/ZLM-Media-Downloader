using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.Engines;

/// <summary>
/// An engine that reads links and downloads them. yt-dlp is the one in use; a second, independent one can be added by
/// implementing this and naming it in Services.Init (a program that is fetched also gets its line in EngineManager).
/// It keeps to the request (quality, format, folder, no account unless given) or fails with the true cause.
/// </summary>
public interface IMediaEngine
{
    string Name { get; }
    /// <summary>It is installed and meant for this link's site.</summary>
    bool CanRead(string url);
    /// <exception cref="AnalyzeException">Every failure, with its cause.</exception>
    Task<MediaInfo> AnalyzeAsync(string url, CancellationToken ct, string? proxy = null, int? ip = null, string? cookiesFromBrowser = null);
    Task<DownloadOutcome> DownloadAsync(DownloadRequest request, IProgress<DownloadProgress>? progress, Action<StageInfo>? stage, Action<string>? log, CancellationToken ct);
}

/// <summary>
/// The main engine, and the alternatives asked only after a technical fault of the engine before them. A site's refusal
/// (bot check, sign-in, private, region, DRM, too many requests) is an answer, not a fault: no other engine is sent after it.
/// </summary>
public sealed class MediaEngines(IMediaEngine main, params IMediaEngine[] alternatives)
{
    public async Task<MediaInfo> AnalyzeAsync(string url, CancellationToken ct, string? proxy = null, int? ip = null, string? cookiesFromBrowser = null)
    {
        try { return await main.AnalyzeAsync(url, ct, proxy, ip, cookiesFromBrowser).ConfigureAwait(false); }
        catch (AnalyzeException e) when (ErrorClassifier.MayBeEngineFault(e.Code) && alternatives.Any(a => a.CanRead(url)))
        {
            foreach (var a in alternatives.Where(a => a.CanRead(url)))
                try { return await a.AnalyzeAsync(url, ct, proxy, ip, cookiesFromBrowser).ConfigureAwait(false) with { Engine = a.Name }; }
                catch (AnalyzeException) { } // the main engine's reason is the one shown
            throw;
        }
    }

    /// <summary>The engine that read the link downloads it: only it understands its own stream links.</summary>
    public async Task<DownloadOutcome> DownloadAsync(DownloadRequest request, IProgress<DownloadProgress>? progress, Action<StageInfo>? stage, Action<string>? log, CancellationToken ct)
    {
        var first = alternatives.FirstOrDefault(a => a.Name == request.Engine) ?? main;
        var outcome = await first.DownloadAsync(request, progress, stage, log, ct).ConfigureAwait(false);
        if (outcome.Success || first != main || !ErrorClassifier.MayBeEngineFault(outcome.Error)) return outcome;
        foreach (var a in alternatives.Where(a => a.CanRead(request.Url)))
        {
            log?.Invoke($"[ZLM] {main.Name} could not do it; trying {a.Name}…");
            var other = await a.DownloadAsync(request with { InfoJsonPath = null }, progress, stage, log, ct).ConfigureAwait(false);
            if (other.Success) return other;
        }
        return outcome;
    }
}
