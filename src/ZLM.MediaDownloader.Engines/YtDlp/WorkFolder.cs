using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace ZLM.MediaDownloader.Engines.YtDlp;

/// <summary>
/// One download's own folder in the app's temp folder: parts, merging, conversion and the finished files. The engines never
/// see the user's folder, so nothing in it can be read, replaced or deleted by them; <see cref="Deliver"/> only adds files there.
/// The same request gets the same folder again, so a retry goes on from what is there; two at once never share one.
/// </summary>
public sealed class WorkFolder : IDisposable
{
    private static readonly ConcurrentDictionary<string, byte> InUse = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _path;

    private WorkFolder(string path)
    {
        _path = path;
        Directory.CreateDirectory(Parts);
        Directory.CreateDirectory(Finished);
    }

    // short names: yt-dlp adds the title, the format and the fragment to them
    public string Parts => Path.Combine(_path, "p");
    public string Finished => Path.Combine(_path, "f");

    public static WorkFolder Take(string temp, DownloadRequest r)
    {
        // what decides the content; not how the link is reached (sign-in, proxy, saved analysis), which a retry may change
        var what = string.Join('\n', r.Url, r.Item, r.Kind, r.FormatId, r.MaxHeight, r.Container, r.AudioFormat, r.AudioQuality, r.CleanAudio, r.AudioLanguage, r.Compatible, r.OutputTemplate, r.Section, r.OutputDirectory);
        var key = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(what)))[..10];
        for (var n = 1; ; n++)
        {
            var path = Path.Combine(temp, n == 1 ? key : $"{key}-{n}");
            if (!InUse.TryAdd(path, 0)) continue;
            try { return new WorkFolder(path); } catch { InUse.TryRemove(path, out _); throw; }
        }
    }

    /// <summary>
    /// Moves everything finished into the user's folder. A file that is already there is never touched: the same content is
    /// simply used, anything else gets " (2)" added to the new name. Returns where <paramref name="wanted"/> ended up.
    /// </summary>
    public List<string> Deliver(IReadOnlyList<string> wanted, string folder)
    {
        var at = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var n = 1; ; n++) // one number for all files that belong together
        {
            var plan = Directory.GetFiles(Finished, "*", SearchOption.AllDirectories).ToDictionary(f => f, f => Target(f, folder, n));
            if (plan.Any(p => File.Exists(p.Value) && !Same(p.Key, p.Value))) continue;
            try { foreach (var (from, to) in plan) { Move(from, to); at[from] = to; } }
            catch (IOException) when (plan.Any(p => File.Exists(p.Key) && File.Exists(p.Value))) { continue; } // another download was first
            return [.. wanted.Select(f => at[f])];
        }
    }

    private string Target(string file, string folder, int n)
    {
        var to = Path.GetFullPath(Path.Combine(folder, Path.GetRelativePath(Finished, file)));
        if (!AppPaths.IsInside(to, folder)) throw new InvalidOperationException("A file name leads outside the download folder.");
        return n == 1 ? to : Path.Combine(Path.GetDirectoryName(to)!, $"{Path.GetFileNameWithoutExtension(to)} ({n}){Path.GetExtension(to)}");
    }

    private static bool Same(string a, string b)
    {
        try
        {
            if (new FileInfo(a).Length != new FileInfo(b).Length) return false;
            using var x = File.OpenRead(a);
            using var y = new FileStream(b, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return SHA256.HashData(x).AsSpan().SequenceEqual(SHA256.HashData(y));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    private static void Move(string from, string to)
    {
        if (File.Exists(to)) { if (!Same(from, to)) throw new IOException("The name was taken meanwhile."); File.Delete(from); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        if (string.Equals(Path.GetPathRoot(from), Path.GetPathRoot(to), StringComparison.OrdinalIgnoreCase)) { File.Move(from, to, overwrite: false); return; }
        // another drive: copied under a name of its own first, so a half copy never carries the file's name
        var half = $"{to}.{Guid.NewGuid().ToString("N")[..8]}.part";
        try { File.Copy(from, half, overwrite: false); File.Move(half, to, overwrite: false); }
        catch { if (File.Exists(half)) File.Delete(half); throw; }
        File.Delete(from);
    }

    /// <summary>After a success: nothing here is needed any more. After a failure it stays, for the retry (the app empties temp when it closes).</summary>
    public void Clear()
    {
        try { Directory.Delete(_path, recursive: true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // held by a virus scanner: emptied at exit
    }

    public void Dispose() => InUse.TryRemove(_path, out _);
}
