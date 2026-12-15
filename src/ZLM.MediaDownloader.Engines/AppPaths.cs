namespace ZLM.MediaDownloader.Engines;

/// <summary>Every folder the app writes to. One root, so uninstall and the cache cleaner know exactly what is ours.</summary>
public sealed class AppPaths
{
    public AppPaths(string? root = null)
    {
        Root = ResolveRoot(root);
        foreach (var d in new[] { Root, Engines, Logs, Cache, Temp }) Directory.CreateDirectory(d);
    }

    /// <summary>The data folder, without creating it (the first-run consent reads settings before anything is written).</summary>
    public static string ResolveRoot(string? root = null) => Path.GetFullPath(root
        ?? Environment.GetEnvironmentVariable("ZLM_DATA_DIR")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZLM Media Downloader"));

    public string Root { get; }
    public string Engines => Path.Combine(Root, "engines");
    public string Logs => Path.Combine(Root, "logs");
    public string Cache => Path.Combine(Root, "cache");
    public string Temp => Path.Combine(Root, "temp");
    public string Database => Path.Combine(Root, "zlm.db");
    public string Settings => Path.Combine(Root, "settings.json");

    /// <summary>True only when <paramref name="path"/> is strictly inside <paramref name="folder"/> (full-path prefix test).</summary>
    public static bool IsInside(string path, string folder)
    {
        var f = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(path).StartsWith(f, StringComparison.OrdinalIgnoreCase);
    }
}
