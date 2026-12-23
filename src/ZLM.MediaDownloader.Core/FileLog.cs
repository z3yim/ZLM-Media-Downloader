using System.Text.RegularExpressions;

namespace ZLM.MediaDownloader.Core;

/// <summary>Local daily log file. Secrets are masked before anything is written; nothing leaves the PC.</summary>
public static partial class FileLog
{
    private static string? _dir;
    private static readonly object Gate = new();

    public static void Init(string folder)
    {
        _dir = folder;
        Directory.CreateDirectory(folder);
        foreach (var old in new DirectoryInfo(folder).GetFiles("zlm-*.log").Where(f => f.LastWriteTimeUtc < DateTime.UtcNow.AddDays(-14))) old.Delete();
    }

    public static void Info(string message) => Write("INFO", message);
    public static void Error(string message, Exception? e = null) => Write("ERROR", e is null ? message : $"{message}: {e}");

    private static void Write(string level, string message)
    {
        if (_dir is null) return;
        var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {Redact(message)}{Environment.NewLine}";
        lock (Gate)
        {
            try { File.AppendAllText(Path.Combine(_dir, $"zlm-{DateTime.Now:yyyyMMdd}.log"), line); }
            catch (IOException) { } // logging must never crash the app
        }
    }

    [GeneratedRegex(@"(?i)(password|passwd|token|cookie|authorization|sig|key)([=:]\s*|""\s*:\s*"")[^\s&""]+")]
    private static partial Regex SecretRegex();

    [GeneratedRegex(@"(?i)(://)[^/\s:@]+:[^/\s@]+@")]
    private static partial Regex UserInfoRegex();

    // a proxy without a scheme ("user:pass@host:8080"), where a word starts
    [GeneratedRegex(@"(^|[\s""'=(,])[^\s/:@""']+:[^\s/@""']+@(?=[\w.\[-])")]
    private static partial Regex BareUserInfoRegex();

    public static string Redact(string s) =>
        BareUserInfoRegex().Replace(UserInfoRegex().Replace(SecretRegex().Replace(s, "$1$2***"), "$1***@"), "$1***@");
}
