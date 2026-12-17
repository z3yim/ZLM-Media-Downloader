using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// Links read in the last minutes, in memory only (UI thread): the same link copied, pasted or downloaded again is not
/// read again, and a download starts from the analysis' JSON instead of reading the site a second time.
/// Nothing is kept on disk except that JSON, in the app's temp folder, for the one download that uses it.
/// </summary>
public static class MediaCache
{
    /// <summary>Stream links in the JSON stay valid for hours on these sites; well inside that, it is read again.</summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(20);
    private const int Capacity = 16;
    private static readonly List<(string Url, MediaInfo Info)> Items = [];

    public static MediaInfo? Get(string url)
    {
        Items.RemoveAll(i => DateTimeOffset.UtcNow - i.Info.ReadAt > MaxAge);
        return Items.FirstOrDefault(i => i.Url == url).Info;
    }

    /// <summary>Read with the user's browser cookies: such results are never kept.</summary>
    public static void Put(string url, MediaInfo info)
    {
        if (info.WithCookies || info.IsPlaylist) return;
        Items.RemoveAll(i => i.Url == url);
        Items.Add((url, info));
        if (Items.Count > Capacity) Items.RemoveAt(0);
    }

    /// <summary>The analysis' JSON as a file for one download, or null (none, too old, or read with cookies).</summary>
    public static string? JsonFile(MediaInfo info)
    {
        if (info.Json is null || info.WithCookies || info.IsPlaylist || DateTimeOffset.UtcNow - info.ReadAt > MaxAge) return null;
        try
        {
            var dir = Path.Combine(Services.Paths.Temp, "info");
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".info.json");
            File.WriteAllText(file, info.Json);
            return file;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; } // the download reads the link itself
    }
}
