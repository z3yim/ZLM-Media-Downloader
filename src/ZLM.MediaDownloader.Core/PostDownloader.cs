using System.Net;
using ZLM.MediaDownloader.Engines;
using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.Core;

/// <summary>
/// Photos and whole sets (Instagram). A photo is saved byte for byte as the site's image server sends it; the videos of a set go
/// through <paramref name="video"/>, the way every video does. Files reach the user's folder through <see cref="WorkFolder"/>,
/// so nothing that is there already is replaced. <paramref name="read"/> reads the post again when a photo's link has run out.
/// </summary>
public sealed class PostDownloader(DownloadRunner video, Func<DownloadRequest, CancellationToken, Task<MediaInfo>> read, Func<string?, HttpClient> client, string temp)
{
    /// <summary>The post as it was read again, once for all the photos of one run.</summary>
    private sealed class Again { public Task<MediaInfo>? Reading; }

    private const long Largest = 50_000_000;

    public Task<DownloadOutcome> RunAsync(DownloadRequest r, IProgress<DownloadProgress> progress, Action<StageInfo> stage, Action<string> log, CancellationToken ct) =>
        r.Kind == DownloadKind.Photo ? PhotoAsync(r, new Again(), progress, log, ct) : r.Kind == DownloadKind.Set ? SetAsync(r, progress, log, ct) : video(r, progress, stage, log, ct);

    /// <summary>One item after the other, in the post's order. One that fails does not stop the rest; it is what a retry asks for.</summary>
    private async Task<DownloadOutcome> SetAsync(DownloadRequest set, IProgress<DownloadProgress> progress, Action<string> log, CancellationToken ct)
    {
        var left = new List<DownloadRequest>();
        DownloadOutcome? why = null;
        var again = new Again();
        long before = 0, now = 0;
        for (var i = 0; i < set.Set.Count; i++)
        {
            var (item, at, saved) = (set.Set[i], i, i - left.Count);
            void Tell(double part, double? speed) => progress.Report(new DownloadProgress(part >= 1 ? "finished" : "downloading", before + now, null, false, speed, null, null)
                { Percent = (at + part) * 100 / set.Set.Count, ItemsDone = saved + (part >= 1 ? 1 : 0) });
            Tell(0, null);
            // a video arrives as two streams, one after the other: the bar never goes back
            var most = 0.0;
            var own = new InlineProgress<DownloadProgress>(p =>
            {
                now = Math.Max(now, p.DownloadedBytes ?? 0);
                Tell(most = Math.Max(most, Math.Min(0.99, (p.Percent ?? 0) / 100)), p.SpeedBytesPerSecond);
            });
            var o = item.Kind == DownloadKind.Photo ? await PhotoAsync(item, again, own, log, ct).ConfigureAwait(false) : await video(item, own, _ => { }, log, ct).ConfigureAwait(false);
            before += now;
            now = 0;
            if (o.Success) { Tell(1, null); continue; }
            left.Add(item);
            why ??= o;
            if (o.Error is ErrorCode.DiskFull or ErrorCode.SaveDenied) { left.AddRange(set.Set.Skip(i + 1)); break; } // the next one would end the same way
        }
        return why is null ? new DownloadOutcome(0, [set.OutputDirectory], ErrorCode.None, null) : new DownloadOutcome(1, [], why.Error, why.ErrorText) { Left = left };
    }

    /// <summary>Only Instagram's own image servers, over HTTPS: the address comes from the site's answer.</summary>
    private static bool IsPhotoServer(Uri? u) => u is { Scheme: "https", IsDefaultPort: true }
        && new[] { ".cdninstagram.com", ".fbcdn.net" }.Any(d => u.Host.EndsWith(d, StringComparison.OrdinalIgnoreCase));

    private async Task<DownloadOutcome> PhotoAsync(DownloadRequest r, Again again, IProgress<DownloadProgress> progress, Action<string> log, CancellationToken ct)
    {
        var o = await FetchAsync(r, progress, log, ct).ConfigureAwait(false);
        if (o.Error != ErrorCode.Expired) return o;
        try
        {
            var post = await (again.Reading ??= read(r, ct)).ConfigureAwait(false);
            var now = post.Items.FirstOrDefault(i => i.Item == r.Item) ?? post;
            return now is { IsPhoto: true, Thumbnail: { } url } && url != r.PhotoUrl ? await FetchAsync(r with { PhotoUrl = url }, progress, log, ct).ConfigureAwait(false) : o;
        }
        catch (AnalyzeException e) { return new DownloadOutcome(1, [], e.Code, e.Message); }
    }

    private async Task<DownloadOutcome> FetchAsync(DownloadRequest r, IProgress<DownloadProgress> progress, Action<string> log, CancellationToken ct)
    {
        static DownloadOutcome Failed(ErrorCode code, string text) => new(1, [], code, text);
        if (!Uri.TryCreate(r.PhotoUrl, UriKind.Absolute, out var u) || !IsPhotoServer(u)) return Failed(ErrorCode.SiteChanged, "The photo's address is not one of the site's image servers.");
        byte[] bytes;
        using (var stop = CancellationTokenSource.CreateLinkedTokenSource(ct))
        {
            stop.CancelAfter(TimeSpan.FromSeconds(60));
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, u);
                req.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
                req.Headers.Accept.ParseAdd("image/jpeg, image/png;q=0.9, image/*;q=0.5");
                using var res = await client(r.Proxy).SendAsync(req, HttpCompletionOption.ResponseHeadersRead, stop.Token).ConfigureAwait(false);
                if (!IsPhotoServer(res.RequestMessage?.RequestUri)) return Failed(ErrorCode.SiteChanged, "The photo's address led to another site.");
                if (!res.IsSuccessStatusCode)
                    return Failed((int)res.StatusCode switch { 403 or 404 or 410 => ErrorCode.Expired, 429 => ErrorCode.RateLimited, >= 500 => ErrorCode.SiteDown, _ => ErrorCode.Unknown }, $"HTTP {(int)res.StatusCode}");
                bytes = await ProxyHttp.ReadCappedAsync(res.Content, Largest, stop.Token).ConfigureAwait(false);
                if (res.Content.Headers.ContentLength is { } whole && whole != bytes.Length) return Failed(ErrorCode.Network, "The connection dropped before the photo was whole.");
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return Failed(ErrorCode.Network, "The site did not answer in time."); }
            catch (Exception e) when (e is HttpRequestException or IOException or WebException) { return Failed(ErrorCode.Network, e.Message); }
            catch (Exception e) when (e is ArgumentException or NotSupportedException or InvalidOperationException) { return Failed(ErrorCode.Unknown, e.Message); } // the proxy setting, or far too large
        }
        if (Extension(bytes) is not { } ext) return Failed(ErrorCode.SiteChanged, "The site's answer is not a picture.");
        progress.Report(new DownloadProgress("downloading", bytes.Length, bytes.Length, false, null, null, null));
        try
        {
            using var work = WorkFolder.Take(temp, r);
            var file = Path.Combine(work.Finished, r.OutputTemplate!.Replace("%(ext)s", ext, StringComparison.Ordinal));
            await File.WriteAllBytesAsync(file, bytes, ct).ConfigureAwait(false);
            var at = work.Deliver([file], r.OutputDirectory);
            work.Clear();
            return new DownloadOutcome(0, at, ErrorCode.None, null);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log("[ZLM] " + e.Message);
            return Failed((e.HResult & 0xFFFF) is 0x70 or 0x27 ? ErrorCode.DiskFull : ErrorCode.SaveDenied, e.Message);
        }
    }

    /// <summary>What the bytes are, by their first ones; null = no picture.</summary>
    public static string? Extension(ReadOnlySpan<byte> b) =>
        b.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]) ? "jpg" : b.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47]) ? "png"
        : b.Length > 12 && b.StartsWith("RIFF"u8) && b[8..].StartsWith("WEBP"u8) ? "webp"
        : b.Length > 12 && b[4..].StartsWith("ftypavif"u8) ? "avif" : b.Length > 12 && b[4..].StartsWith("ftyphei"u8) ? "heic" : null;

    /// <summary>A post's title as part of a file or folder name: nothing Windows refuses, and short enough for a long path.</summary>
    public static string SafeName(string title)
    {
        var bad = Path.GetInvalidFileNameChars();
        var s = string.Join(' ', new string([.. title.Select(c => bad.Contains(c) || char.IsControl(c) ? ' ' : c)]).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (s.Length > 80) s = s[..(char.IsHighSurrogate(s[79]) ? 79 : 80)];
        s = s.Trim().TrimEnd('.');
        return s.Length == 0 ? "Instagram" : s;
    }
}
