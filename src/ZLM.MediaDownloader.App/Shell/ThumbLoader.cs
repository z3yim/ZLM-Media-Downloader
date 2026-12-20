using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using ZLM.MediaDownloader.Core;

namespace ZLM.MediaDownloader.App;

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

    /// <summary>Decoded width in pixels: small for a list, large for the stage.</summary>
    public static readonly DependencyProperty DecodeWidthProperty =
        DependencyProperty.RegisterAttached("DecodeWidth", typeof(int), typeof(ThumbLoader), new PropertyMetadata(320));
    public static int GetDecodeWidth(DependencyObject o) => (int)o.GetValue(DecodeWidthProperty);
    public static void SetDecodeWidth(DependencyObject o, int v) => o.SetValue(DecodeWidthProperty, v);

    /// <summary>Black and white copy (the picture fills with colour as the download runs).</summary>
    public static readonly DependencyProperty GrayProperty =
        DependencyProperty.RegisterAttached("Gray", typeof(bool), typeof(ThumbLoader), new PropertyMetadata(false));
    public static bool GetGray(DependencyObject o) => (bool)o.GetValue(GrayProperty);
    public static void SetGray(DependencyObject o, bool v) => o.SetValue(GrayProperty, v);

    /// <summary>A few soft patches of the picture's colours instead of the picture: the light around it.</summary>
    public static readonly DependencyProperty SoftProperty =
        DependencyProperty.RegisterAttached("Soft", typeof(bool), typeof(ThumbLoader), new PropertyMetadata(false));
    public static bool GetSoft(DependencyObject o) => (bool)o.GetValue(SoftProperty);
    public static void SetSoft(DependencyObject o, bool v) => o.SetValue(SoftProperty, v);

    private static async void OnUrlChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Image img) return;
        img.Source = null;
        if (e.NewValue is not string url || !Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https")) return;
        try
        {
            BitmapSource src;
            try { src = await LoadAsync(u, GetDecodeWidth(img), GetGray(img), GetSoft(img)); }
            catch (HttpRequestException) when (u.AbsolutePath.EndsWith("/maxresdefault.jpg", StringComparison.Ordinal))
            {
                // not every YouTube video has the full-size picture
                src = await LoadAsync(new Uri(u.AbsoluteUri.Replace("/maxresdefault.jpg", "/hqdefault.jpg", StringComparison.Ordinal)), GetDecodeWidth(img), GetGray(img), GetSoft(img));
            }
            if (GetUrl(img) == url) img.Source = src; // still the same item (rows are recycled)
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or NotSupportedException or OperationCanceledException
                                       or InvalidOperationException or ArgumentException or UnauthorizedAccessException)
        {
            FileLog.Info($"Thumbnail not shown ({u.Host}): {ex.Message}"); // the row keeps its placeholder
        }
    }

    // one download per picture even when several images show it at once (the light, the picture and its black and white copy); UI thread only
    private static readonly Dictionary<string, Task<string>> Fetching = [];

    private static async Task<BitmapSource> LoadAsync(Uri u, int width, bool gray, bool soft)
    {
        var file = await FileAsync(u);
        return await Task.Run(() => Decode(file, soft ? 48 : width, gray, soft));
    }

    /// <summary>The picture as a file in the app's cache, fetched once however many ask (UI thread).</summary>
    public static async Task<string> FileAsync(Uri u)
    {
        if (!Fetching.TryGetValue(u.AbsoluteUri, out var fetch)) Fetching[u.AbsoluteUri] = fetch = FetchAsync(u);
        try { return await fetch; }
        finally { Fetching.Remove(u.AbsoluteUri); }
    }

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
            using var res = await Services.Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token);
            res.EnsureSuccessStatusCode();
            if (res.Content.Headers.ContentLength > 15_000_000) throw new InvalidOperationException("thumbnail too large");
            var bytes = await res.Content.ReadAsByteArrayAsync(cts.Token);
            var tmp = file + ".tmp";
            await File.WriteAllBytesAsync(tmp, bytes, cts.Token);
            File.Move(tmp, file, true);
        }
        return file;
    }

    private static BitmapSource Decode(string file, int width, bool gray, bool soft)
    {
        {   // decoded off the UI thread, frozen so the UI thread can use it
            using var fs = File.OpenRead(file);
            var b = new BitmapImage();
            b.BeginInit();
            b.StreamSource = fs;
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            b.DecodePixelWidth = width;
            b.EndInit();
            b.Freeze();
            var p = soft ? Soften(b) : b;
            if (!gray) return p;
            var g = new FormatConvertedBitmap(p, System.Windows.Media.PixelFormats.Gray8, null, 0);
            g.Freeze();
            return (BitmapSource)g;
        }
    }

    /// <summary>A tiny copy blurred once here, so drawing it large costs nothing (no live blur effect).</summary>
    private static BitmapSource Soften(BitmapSource b)
    {
        var c = new FormatConvertedBitmap(b, System.Windows.Media.PixelFormats.Bgr32, null, 0);
        int w = c.PixelWidth, h = c.PixelHeight, r = 3;
        byte[] a = new byte[w * h * 4], t = new byte[a.Length];
        c.CopyPixels(a, w * 4, 0);
        for (var pass = 0; pass < 6; pass++) // across, down, three times over: close to a Gaussian blur
        {
            var across = pass % 2 == 0;
            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) for (var k = 0; k < 3; k++)
            {
                var sum = 0;
                for (var d = -r; d <= r; d++)
                    sum += a[((across ? y : Math.Clamp(y + d, 0, h - 1)) * w + (across ? Math.Clamp(x + d, 0, w - 1) : x)) * 4 + k];
                t[(y * w + x) * 4 + k] = (byte)(sum / (2 * r + 1));
            }
            (a, t) = (t, a);
        }
        var s = BitmapSource.Create(w, h, 96, 96, System.Windows.Media.PixelFormats.Bgr32, null, a, w * 4);
        s.Freeze();
        return s;
    }
}
