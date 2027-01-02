using ZLM.MediaDownloader.App.ViewModels;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// The one way a link is read, for the screen and the popups (UI thread): from the last minutes' results, together with
/// a reading of the same link already under way, or by the engine. Uses the site's sign-in only after the site asked for it.
/// </summary>
public static class LinkReader
{
    private sealed class Run { public required Task<MediaInfo> Reading; public required CancellationTokenSource Stop; public int Waiting; }
    private static readonly Dictionary<string, Run> Runs = [];

    /// <param name="browser">A browser the user chose for this link ("firefox"), or null.</param>
    /// <exception cref="AnalyzeException">Every failure, with its cause.</exception>
    public static async Task<MediaInfo> ReadAsync(string url, CancellationToken ct, string? browser = null)
    {
#if DEBUG
        // pictures of the window without the site: a reading of its own in the test folder
        if (Environment.GetEnvironmentVariable("ZLM_TEST_READING") is { Length: > 0 } sample)
        {
            var read = await System.IO.File.ReadAllTextAsync(sample, ct);
            await Task.Delay(300, ct);
            return read.Split('|') is ["fail", var code, var words] ? throw new AnalyzeException(Enum.Parse<ErrorCode>(code), words) : MediaInfo.Parse(read) with { Json = read };
        }
#endif
        if (browser is null && MediaCache.Get(url) is { } known) return known;
        var key = url + "|" + browser;
        if (!Runs.TryGetValue(key, out var run))
        {
            var stop = new CancellationTokenSource();
            Runs[key] = run = new Run { Stop = stop, Reading = StartAsync(url, browser, stop.Token) };
            _ = run.Reading.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted); // logged there; everyone may have left before it failed
        }
        run.Waiting++;
        try { return await run.Reading.WaitAsync(ct); }
        finally
        {
            if (--run.Waiting == 0)
            {
                if (Runs.GetValueOrDefault(key) == run) Runs.Remove(key);
                if (!run.Reading.IsCompleted) run.Stop.Cancel(); // nobody is waiting any more
            }
        }
    }

    private static async Task<MediaInfo> StartAsync(string url, string? browser, CancellationToken ct)
    {
        var site = Platform.Detect(url).Id;
        var took = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            await EngineCare.Current.EnsureReadyAsync(ct);
            var s = Services.S;
            var cookies = browser ?? SiteSignIn.CookiesFor(site);
            MediaInfo info;
            try { info = await Task.Run(() => Services.Media.AnalyzeAsync(url, ct, s.Proxy, s.ForceIpVersion, cookies), ct); }
            catch (AnalyzeException e) when (cookies is null && ErrorClassifier.NeedsSignIn(e.Code) && SiteSignIn.Ask(site) is { } session)
            {
                info = await Task.Run(() => Services.Media.AnalyzeAsync(url, ct, s.Proxy, s.ForceIpVersion, session), ct);
            }
            if (info.IsPlaylist) throw new AnalyzeException(ErrorCode.Playlist, "playlist");
            // a photo does not say its size: measured here, so its frame is right the first time it is shown
            if ((info.Items.FirstOrDefault() ?? info) is { IsPhoto: true } photo) await Task.WhenAny(ThumbLoader.MeasureAsync(photo.Thumbnail), Task.Delay(3000, ct));
            MediaCache.Put(url, info);
            FileLog.Info($"Link read ({site}{(info.CookiesFrom is null ? "" : ", signed in")}) in {took.ElapsedMilliseconds} ms");
            return info;
        }
        catch (AnalyzeException e)
        {
            FileLog.Info($"Link not read ({site}, {e.Code}) in {took.ElapsedMilliseconds} ms: {UrlText.HideLinks(e.Message)}");
            EngineCare.Current.CheckAfter(e.Code);
            throw;
        }
    }
}
