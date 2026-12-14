using ZLM.MediaDownloader.Engines;

namespace ZLM.MediaDownloader.Core;

/// <summary>
/// Automatic clean-up of the app's own leftovers, on exit and again at the next start (after a crash). It only ever
/// touches folders inside the app's data folder: cache (thumbnails, yt-dlp cache), temp (unfinished and cancelled
/// downloads, merge and conversion parts, engine update downloads), old logs and the download history file of
/// earlier versions. Finished downloads, engines and settings are never touched.
/// </summary>
public sealed class CacheManager(AppPaths paths)
{
    public long SizeBytes() => new[] { paths.Cache, paths.Temp }.Where(Directory.Exists)
        .SelectMany(d => new DirectoryInfo(d).EnumerateFiles("*", SearchOption.AllDirectories)).Sum(f => f.Length);

    /// <summary>Empties cache and temp. Files still in use (a running engine) are skipped.</summary>
    public int Clear()
    {
        var removed = 0;
        foreach (var root in new[] { paths.Cache, paths.Temp }) removed += Empty(root, _ => true);
        return removed;
    }

    /// <summary>Everything <see cref="Clear"/> does, plus the session logs, crash dumps and the old history database.</summary>
    public int CleanAll()
    {
        var removed = Clear();
        removed += Empty(paths.Logs, _ => true);
        foreach (var name in new[] { "zlm.db", "zlm.db-wal", "zlm.db-shm", "zlm.db-journal" })
            removed += Remove(new FileInfo(Path.Combine(paths.Root, name)), paths.Root);
        foreach (var dump in new DirectoryInfo(paths.Root).EnumerateFiles("*.dmp")) removed += Remove(dump, paths.Root);
        foreach (var tmp in new DirectoryInfo(paths.Root).EnumerateFiles("*.tmp")) removed += Remove(tmp, paths.Root); // half-written settings
        return removed;
    }

    private static int Empty(string root, Func<FileSystemInfo, bool> pick)
    {
        if (!Directory.Exists(root)) return 0;
        var n = 0;
        foreach (var entry in new DirectoryInfo(root).EnumerateFileSystemInfos())
            if (pick(entry)) n += Remove(entry, root);
        return n;
    }

    private static int Remove(FileSystemInfo entry, string root)
    {
        if (!entry.Exists || !AppPaths.IsInside(entry.FullName, root)) return 0;
        try
        {
            if (entry.LinkTarget is not null) entry.Delete(); // the link itself, never what it points to
            else if (entry is DirectoryInfo d) d.Delete(true);
            else entry.Delete();
            return 1;
        }
        catch (IOException) { return 0; } // in use by a running engine
        catch (UnauthorizedAccessException) { return 0; }
    }
}
