using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using ZLM.MediaDownloader.Core;

namespace ZLM.MediaDownloader.App;

public sealed record PhotoSize(int Width, int Height, long Bytes);

/// <summary>
/// local:ThumbLoader.Url="{Binding ThumbnailUrl}" on an Image. Downloads with our HttpClient (some CDNs refuse WPF's
/// built-in loader), asks for JPEG/PNG rather than WebP, caches in the app's cache folder, decodes off the UI thread.
/// </summary>
public static class ThumbLoader
{
    public static readonly DependencyProperty UrlProperty =
        DependencyProperty.RegisterAttached("Url", typeof(string), typeof(ThumbLoader), new PropertyMetadata(null, OnUrlChanged));

    public static string? GetUrl(DependencyObject o) => (string?)o.GetValue(UrlProperty);
    public static void SetUrl(DependencyObject o, string? v) => o.SetValue(UrlProperty, v);

    /// <summary>The picture is on its way.</summary>
    public static readonly DependencyProperty LoadingProperty = DependencyProperty.RegisterAttached("Loading", typeof(bool), typeof(ThumbLoader));
    public static bool GetLoading(DependencyObject o) => (bool)o.GetValue(LoadingProperty);

    private static async void OnUrlChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Image img) return;
        img.Source = null;
        if (e.NewValue is not string url || !Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https")) { img.SetValue(LoadingProperty, false); return; }
        img.SetValue(LoadingProperty, true);
        try
        {
            var src = await LoadAsync(u);
            if (GetUrl(img) == url) img.Source = src; // still the same item (rows are recycled)
        }
        catch (Exception ex) when (Expected(ex))
        {
            FileLog.Info($"Thumbnail not shown ({u.Host}): {ex.Message}"); // the row keeps its placeholder
        }
        if (GetUrl(img) == url) img.SetValue(LoadingProperty, false);
    }

    private static bool Expected(Exception e) => e is HttpRequestException or IOException or NotSupportedException or OperationCanceledException
        or InvalidOperationException or ArgumentException or UnauthorizedAccessException;

    // one download per picture even when several images show it at once (the window and the popup); UI thread only
    private static readonly Dictionary<string, Task<string>> Fetching = [];

    private static async Task<BitmapSource> LoadAsync(Uri u)
    {
        while (true)
            try
            {
                var file = await FileAsync(u);
                return await Task.Run(() => Decode(file, bars: u.AbsolutePath.EndsWith("/hqdefault.jpg", StringComparison.Ordinal)));
            }
            catch (HttpRequestException) when (Next(u) is { } other) { u = other; }
    }

    /// <summary>Not every YouTube video has every picture: the upright original, the full size, the middle size, the one that always exists.</summary>
    private static Uri? Next(Uri u)
    {
        string[] names = ["/oardefault.jpg", "/maxresdefault.jpg", "/hq720.jpg", "/hqdefault.jpg"];
        var at = u.Host == "i.ytimg.com" ? Array.FindIndex(names, n => u.AbsolutePath.EndsWith(n, StringComparison.Ordinal)) : -1;
        return at < 0 || at == names.Length - 1 ? null : new Uri(u.AbsoluteUri.Replace(names[at], names[at + 1], StringComparison.Ordinal));
    }

    /// <summary>The picture as a file in the app's cache, fetched once however many ask (UI thread).</summary>
    public static async Task<string> FileAsync(Uri u)
    {
        if (!Fetching.TryGetValue(u.AbsoluteUri, out var fetch)) Fetching[u.AbsoluteUri] = fetch = FetchAsync(u);
        try { return await fetch; }
        finally { Fetching.Remove(u.AbsoluteUri); }
    }

    private static readonly Dictionary<string, PhotoSize> Sizes = [];

    /// <summary>A photo's own size, once it was measured.</summary>
    public static PhotoSize? SizeOf(string? url) => url is not null ? Sizes.GetValueOrDefault(url) : null;

    /// <summary>Fetches the photo and measures it; null when it cannot be had (UI thread).</summary>
    public static async Task<PhotoSize?> MeasureAsync(string? url)
    {
        if (SizeOf(url) is { } known) return known;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme != "https") return null;
        try
        {
            var file = await FileAsync(u);
            var size = await Task.Run(() =>
            {
                using var fs = File.OpenRead(file);
                var head = BitmapDecoder.Create(fs, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0];
                return new PhotoSize(head.PixelWidth, head.PixelHeight, fs.Length);
            });
            if (Sizes.Count > 500) Sizes.Clear();
            return Sizes[url] = size;
        }
        catch (Exception e) when (Expected(e)) { return null; }
    }

    private static readonly Dictionary<string, Task<IReadOnlyList<PictureVersion>>> Pictures = [];

    /// <summary>The pictures YouTube has for a video, the best first; asked for once however many show it (UI thread). Empty = none, or not to be reached now.</summary>
    public static async Task<IReadOnlyList<PictureVersion>> PicturesAsync(string id, string? json)
    {
        if (Pictures.Count > 200) Pictures.Clear();
        try
        {
            if (!Pictures.TryGetValue(id, out var find))
            {
                var http = Client();
                Pictures[id] = find = Task.Run(() => YouTubePicture.FindAsync(id, json, http, CancellationToken.None));
            }
            return await find;
        }
        catch (Exception e) when (Expected(e))
        {
            Pictures.Remove(id);
            FileLog.Info($"Thumbnail not measured: {UrlText.HideLinks(e.Message)}");
            return [];
        }
    }

    private static (string Proxy, HttpClient Client)? _viaProxy;

    /// <summary>The proxy set for downloads also carries the pictures, from the moment it is changed.</summary>
    private static HttpClient Client() => ClientFor(Services.S.Proxy);

    public static HttpClient ClientFor(string? proxy)
    {
        if (string.IsNullOrWhiteSpace(proxy)) return Services.Http;
        // shortcut: a client left behind by a proxy change is not disposed (requests may still use it); proxies change rarely
        lock (Fetching) // a photo's download asks from its own thread
        {
            if (_viaProxy is not { } c || c.Proxy != proxy) _viaProxy = c = (proxy, ProxyHttp.Create(proxy, TimeSpan.FromSeconds(30)));
            return c.Client;
        }
    }

    private const long Largest = 15_000_000;

    private static async Task<string> FetchAsync(Uri u)
    {
        var dir = Path.Combine(Services.Paths.Cache, "thumbs");
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(u.AbsoluteUri)))[..24] + ".img");
        if (!File.Exists(file))
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            using var req = new HttpRequestMessage(HttpMethod.Get, u);
            req.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
            req.Headers.Accept.ParseAdd("image/jpeg, image/png;q=0.9, image/*;q=0.5");
            using var res = await Client().SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token);
            res.EnsureSuccessStatusCode();
            var bytes = await ProxyHttp.ReadCappedAsync(res.Content, Largest, cts.Token); // stops at the limit, told the length or not
            var tmp = file + ".tmp";
            await File.WriteAllBytesAsync(tmp, bytes, cts.Token);
            File.Move(tmp, file, true);
        }
        return file;
    }

    private const int Widest = 1920; // enough for the largest window at 200 %; smaller pictures keep their own pixels

    private static BitmapSource Decode(string file, bool bars)
    {
        // decoded off the UI thread, frozen so the UI thread can use it
        using var fs = File.OpenRead(file);
        var head = BitmapDecoder.Create(fs, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0];
        ProxyHttp.CheckPixels(head.PixelWidth, head.PixelHeight); // from the header, before anything is decoded; cached files too
        var wide = head.PixelWidth > Widest;
        fs.Position = 0;
        var b = new BitmapImage();
        b.BeginInit();
        b.StreamSource = fs;
        b.CacheOption = BitmapCacheOption.OnLoad;
        b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        if (wide) b.DecodePixelWidth = Widest;
        b.EndInit();
        b.Freeze();
        BitmapSource p = bars ? WithoutBars(b) : b;
        p.Freeze();
        return p;
    }

    /// <summary>YouTube's 4:3 picture of a 16:9 video has black bars above and below: they go, the picture stays whole.</summary>
    private static BitmapSource WithoutBars(BitmapSource b)
    {
        var bar = (b.PixelHeight - b.PixelWidth * 9 / 16) / 2;
        if (bar < 8) return b;
        var g = new FormatConvertedBitmap(b, System.Windows.Media.PixelFormats.Gray8, null, 0);
        var px = new byte[b.PixelWidth * b.PixelHeight];
        g.CopyPixels(px, b.PixelWidth, 0);
        var edge = (bar - 4) * b.PixelWidth;
        return px.AsSpan(0, edge).IndexOfAnyExceptInRange((byte)0, (byte)24) < 0 && px.AsSpan(px.Length - edge).IndexOfAnyExceptInRange((byte)0, (byte)24) < 0
            ? new CroppedBitmap(b, new Int32Rect(0, bar, b.PixelWidth, b.PixelHeight - 2 * bar)) : b;
    }
}
