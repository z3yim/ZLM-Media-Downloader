namespace ZLM.MediaDownloader.Engines.YtDlp;

public enum ErrorCode
{
    None, Unknown, Network, RateLimited, Private, LoginRequired, BotCheck, GeoBlocked, Unavailable, Unsupported,
    Drm, DiskFull, EngineMissing, InvalidUrl, LiveNotSupported, FileMissing, Cancelled, NoAudio,
}

/// <summary>Turns yt-dlp / ffmpeg error text into a typed code. Only codes we recognise get a specific message.</summary>
public static class ErrorClassifier
{
    private static readonly (ErrorCode Code, string[] Needles)[] Rules =
    [
        (ErrorCode.NoAudio, ["unable to obtain file audio codec"]), // ffprobe found no sound track to turn into audio
        (ErrorCode.DiskFull, ["No space left on device", "Errno 28", "not enough space on the disk", "There is not enough space"]),
        (ErrorCode.BotCheck, ["confirm you're not a bot", "confirm you’re not a bot", "Sign in to confirm"]),
        (ErrorCode.Private, ["Private video", "This video is private", "is private", "private account"]),
        (ErrorCode.Drm, ["DRM", "drm protected"]),
        (ErrorCode.GeoBlocked, ["IP address is blocked", "not available in your country", "geo restriction", "geo-restricted", "blocked it in your country", "available in your location"]),
        (ErrorCode.LoginRequired, ["login required", "Login required", "requires authentication", "log in", "Log in", "sign in", "Sign in", "--cookies", "account cookies", "age-restricted", "inappropriate for some users"]),
        (ErrorCode.RateLimited, ["HTTP Error 429", "Too Many Requests", "rate-limit", "rate limit"]),
        (ErrorCode.Unsupported, ["Unsupported URL", "no suitable extractor"]),
        (ErrorCode.Unavailable, ["Video unavailable", "has been removed", "This video is unavailable", "does not exist", "HTTP Error 404", "not available", "No video formats found", "Requested format is not available"]),
        (ErrorCode.Network, ["timed out", "getaddrinfo failed", "Connection reset", "Unable to download webpage", "Errno 11001", "Network is unreachable", "Connection refused", "Remote end closed", "IncompleteRead", "HTTP Error 5", "SSL", "Failed to resolve"]),
    ];

    public static ErrorCode Classify(IEnumerable<string> lines)
    {
        var errors = lines.Where(l => l.Contains("ERROR", StringComparison.Ordinal) || l.Contains("Error", StringComparison.Ordinal)).ToList();
        if (errors.Count == 0) errors = lines.ToList();
        foreach (var (code, needles) in Rules)
            if (errors.Any(l => needles.Any(n => l.Contains(n, StringComparison.Ordinal)))) return code;
        return ErrorCode.Unknown;
    }

    /// <summary>Errors worth an automatic retry. Never disk-full, private, or anything the user must fix.</summary>
    public static bool IsTransient(ErrorCode c) => c is ErrorCode.Network or ErrorCode.RateLimited;

    public static string? LastErrorLine(IEnumerable<string> lines) =>
        lines.LastOrDefault(l => l.StartsWith("ERROR", StringComparison.Ordinal))?.Replace("ERROR: ", "", StringComparison.Ordinal);
}
