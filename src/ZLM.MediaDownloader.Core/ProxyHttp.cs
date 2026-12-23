using System.Net;

namespace ZLM.MediaDownloader.Core;

/// <summary>
/// The app's own requests (thumbnails) through the proxy the user set for downloads. When the proxy is invalid, unsupported
/// or down, the request fails: it never goes out directly instead.
/// </summary>
public static class ProxyHttp
{
    public static HttpClient Create(string proxy, TimeSpan timeout)
    {
        var text = proxy.Trim();
        if (!text.Contains("://", StringComparison.Ordinal)) text = "http://" + text; // like yt-dlp: no scheme means http
        if (!Uri.TryCreate(text, UriKind.Absolute, out var u) || u.Host.Length == 0) throw new ArgumentException("The proxy address is not valid.");
        // .NET's SOCKS5 sends the host name to the proxy, never resolving it here: that is what socks5h asks for
        var scheme = u.Scheme == "socks5h" ? "socks5" : u.Scheme;
        if (scheme is not ("http" or "https" or "socks4" or "socks4a" or "socks5")) throw new NotSupportedException($"A {u.Scheme} proxy is not supported here.");
        var web = new WebProxy(new UriBuilder(u) { Scheme = scheme, UserName = "", Password = "" }.Uri) { BypassProxyOnLocal = false };
        if (u.UserInfo.Length > 0) // WebProxy does not read them from the address
        {
            var parts = u.UserInfo.Split(':', 2);
            web.Credentials = new NetworkCredential(Uri.UnescapeDataString(parts[0]), parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : "");
        }
        return new HttpClient(new SocketsHttpHandler { Proxy = web, UseProxy = true }) { Timeout = timeout };
    }

    /// <summary>The body, read only up to <paramref name="max"/> bytes, whether or not the server says how long it is.</summary>
    public static async Task<byte[]> ReadCappedAsync(HttpContent content, long max, CancellationToken ct)
    {
        if (content.Headers.ContentLength > max) throw new InvalidOperationException("The response is too large.");
        await using var src = await content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        using var mem = new MemoryStream();
        var buf = new byte[1 << 16];
        int n;
        while ((n = await src.ReadAsync(buf, ct).ConfigureAwait(false)) > 0)
        {
            if (mem.Length + n > max) throw new InvalidOperationException("The response is too large.");
            mem.Write(buf, 0, n);
        }
        return mem.ToArray();
    }

    /// <summary>A picture this many pixels would take gigabytes to decode; a thumbnail never has them.</summary>
    public const long MaxPixels = 50_000_000;

    public static void CheckPixels(int width, int height)
    {
        if (width <= 0 || height <= 0 || (long)width * height > MaxPixels) throw new InvalidOperationException($"The picture's size ({width}×{height}) is not a thumbnail's.");
    }
}
