using System.Buffers.Binary;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ZLM.MediaDownloader.Core;

/// <summary>One picture YouTube has for a video, with the size its own bytes say.</summary>
public sealed record PictureVersion(string Url, int Width, int Height, long Bytes)
{
    public long Pixels => (long)Width * Height;
}

/// <summary>
/// The thumbnail of a YouTube video, straight from YouTube's public image servers: no sign-in, no engine, no conversion. The
/// size of every version is read from the start of the picture itself, never from its name or its place in a list.
/// </summary>
public static partial class YouTubePicture
{
    // the author's picture in every size, today's and tomorrow's; "maxres1", "hq2", "3" are frames of the video that nobody chose
    [GeneratedRegex(@"^/vi(?:_webp)?/([A-Za-z0-9_-]{11})/(?:[a-z]*default|[a-z]+\d{3,4})(?:_live|_custom_\d+)?\.(?:jpg|webp)$")]
    private static partial Regex Name();

    [GeneratedRegex(@"^i\d?\.ytimg\.com$")]
    private static partial Regex Host();

    /// <summary>YouTube's own image servers over HTTPS, and only this video's picture.</summary>
    public static bool IsOf(string id, Uri? u) => u is { Scheme: "https", IsDefaultPort: true, UserInfo: "" } && Host().IsMatch(u.Host)
        && Name().Match(u.AbsolutePath) is { Success: true } m && m.Groups[1].Value == id;

    /// <summary>Every version that is really there, the best first. Empty = YouTube has none for this video.</summary>
    /// <param name="json">What yt-dlp read about the video, when it did: it may list sizes that are not known here.</param>
    /// <exception cref="HttpRequestException">A version could not be asked for: it might be the best one, so no smaller one is given in its place.</exception>
    public static async Task<IReadOnlyList<PictureVersion>> FindAsync(string id, string? json, HttpClient http, CancellationToken ct)
    {
        IEnumerable<string> Named(params string[] names) => names.SelectMany(n => new[] { $"https://i.ytimg.com/vi/{id}/{n}.jpg", $"https://i.ytimg.com/vi_webp/{id}/{n}.webp" });
        var found = new List<PictureVersion>();
        async Task Ask(IEnumerable<string> urls) => found.AddRange((await Task.WhenAll(urls.Distinct().Select(async u =>
        {
            try { return await MeasureAsync(id, u, http, ct).ConfigureAwait(false); }
            catch (HttpRequestException) { return await MeasureAsync(id, u, http, ct).ConfigureAwait(false); } // once more, then it counts
        })).ConfigureAwait(false)).OfType<PictureVersion>());

        await Ask(Named("oardefault", "maxresdefault", "hq720").Concat(Listed(id, json))).ConfigureAwait(false);
        if (!found.Any(v => v.Pixels > 640 * 480)) await Ask(Named("sddefault", "hqdefault", "mqdefault")).ConfigureAwait(false);
        // the same size more than once: the picture's own proportions, then the format every program opens, then the least compressed
        return [.. found.OrderByDescending(v => v.Pixels).ThenByDescending(v => v.Url.Contains("/oar", StringComparison.Ordinal))
            .ThenByDescending(v => v.Url.Contains(".jpg", StringComparison.Ordinal)).ThenByDescending(v => v.Bytes)];
    }

    /// <summary>What yt-dlp lists beyond the names above: only what may be larger than they are.</summary>
    private static IEnumerable<string> Listed(string id, string? json)
    {
        if (json is null) return [];
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("thumbnails", out var all) || all.ValueKind != JsonValueKind.Array) return [];
            static int? Of(JsonElement t, string p) => t.TryGetProperty(p, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : null;
            return all.EnumerateArray().Where(t => t.ValueKind == JsonValueKind.Object && t.TryGetProperty("url", out var u) && u.ValueKind == JsonValueKind.String
                    && Uri.TryCreate(u.GetString(), UriKind.Absolute, out var at) && IsOf(id, at) && ((long?)Of(t, "width") * Of(t, "height") ?? long.MaxValue) > 1280 * 720)
                .Select(t => t.GetProperty("url").GetString()!).Take(6).ToList();
        }
        catch (JsonException) { return []; }
    }

    /// <summary>Reads only the start of the picture. Null = not there, a stand-in, or no picture.</summary>
    private static async Task<PictureVersion?> MeasureAsync(string id, string url, HttpClient http, CancellationToken ct)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        stop.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            using var res = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, stop.Token).ConfigureAwait(false);
            if ((int)res.StatusCode is 429 or >= 500) throw new HttpRequestException($"HTTP {(int)res.StatusCode}");
            if (!res.IsSuccessStatusCode || !IsOf(id, res.RequestMessage?.RequestUri)) return null; // a missing one is "404" with a grey picture
            await using var s = await res.Content.ReadAsStreamAsync(stop.Token).ConfigureAwait(false);
            var head = new byte[1 << 18]; // the size comes after the camera's notes and the colour profile
            for (var n = 0; n < head.Length;)
            {
                var got = await s.ReadAsync(head.AsMemory(n, Math.Min(1 << 14, head.Length - n)), stop.Token).ConfigureAwait(false);
                if (got == 0) return null;
                n += got;
                if (SizeOf(head.AsSpan(0, n)) is var (w, h)) return Fits(w, h) ? new PictureVersion(url, w, h, res.Content.Headers.ContentLength ?? 0) : null;
            }
            return null;
        }
        catch (IOException e) { throw new HttpRequestException(e.Message, e); }
        catch (OperationCanceledException e) when (!ct.IsCancellationRequested) { throw new HttpRequestException("The site did not answer in time.", e); }
    }

    /// <summary>120×90 is YouTube's stand-in for a picture that does not exist.</summary>
    private static bool Fits(int w, int h) => w > 0 && h > 0 && (long)w * h is > 120 * 90 and <= ProxyHttp.MaxPixels;

    /// <summary>The whole file is there, from its first to its last bytes, and it is not a stand-in.</summary>
    public static bool IsWhole(ReadOnlySpan<byte> b) => SizeOf(b) is var (w, h) && Fits(w, h) && (PostDownloader.Extension(b) == "webp"
        ? BinaryPrimitives.ReadUInt32LittleEndian(b[4..]) + 8 == b.Length
        : b.TrimEnd((byte)0).EndsWith((ReadOnlySpan<byte>)[0xFF, 0xD9]));

    /// <summary>Width and height as a JPEG's or a WebP's own header says them; null = not there yet, or another format.</summary>
    public static (int Width, int Height)? SizeOf(ReadOnlySpan<byte> b)
    {
        if (PostDownloader.Extension(b) == "webp")
        {
            if (b.Length < 30) return null;
            var kind = b[12..16];
            if (kind.SequenceEqual("VP8 "u8)) return (BinaryPrimitives.ReadUInt16LittleEndian(b[26..]) & 0x3FFF, BinaryPrimitives.ReadUInt16LittleEndian(b[28..]) & 0x3FFF);
            if (kind.SequenceEqual("VP8L"u8)) { var v = BinaryPrimitives.ReadUInt32LittleEndian(b[21..]); return ((int)(v & 0x3FFF) + 1, (int)(v >> 14 & 0x3FFF) + 1); }
            return kind.SequenceEqual("VP8X"u8) ? ((b[24] | b[25] << 8 | b[26] << 16) + 1, (b[27] | b[28] << 8 | b[29] << 16) + 1) : null;
        }
        if (PostDownloader.Extension(b) != "jpg") return null;
        for (var i = 2; i + 9 <= b.Length && b[i] == 0xFF;)
        {
            var mark = b[i + 1];
            if (mark == 0xFF) { i++; continue; } // filling
            if (mark is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC)) return (BinaryPrimitives.ReadUInt16BigEndian(b[(i + 7)..]), BinaryPrimitives.ReadUInt16BigEndian(b[(i + 5)..]));
            if (mark is 0xD9 or 0xDA) return null;
            i += 2 + BinaryPrimitives.ReadUInt16BigEndian(b[(i + 2)..]);
        }
        return null;
    }
}
