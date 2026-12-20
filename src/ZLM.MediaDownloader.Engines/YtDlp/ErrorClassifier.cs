namespace ZLM.MediaDownloader.Engines.YtDlp;

public enum ErrorCode
{
    None, Unknown, Network, RateLimited, Private, LoginRequired, BotCheck, GeoBlocked, Unavailable, Unsupported,
    Drm, DiskFull, EngineMissing, InvalidUrl, LiveNotSupported, FileMissing, Cancelled, NoAudio,
    /// <summary>The site refused a media link it had given out (HTTP 403/410): expired, or tied to another session.</summary>
    Expired,
    /// <summary>The site itself answers with an error (HTTP 5xx).</summary>
    SiteDown,
    /// <summary>The site's pages no longer match what the engine expects: an engine update is the usual cure.</summary>
    SiteChanged,
    /// <summary>The post holds no video (photos, or sound only).</summary>
    NoVideo,
    /// <summary>The site lists the media but offers no stream that can be downloaded right now.</summary>
    FormatMissing,
    /// <summary>The download folder or file cannot be written.</summary>
    SaveDenied,
    /// <summary>FFmpeg could not merge or convert the downloaded streams.</summary>
    ProcessingFailed,
    /// <summary>An engine is present but does not run.</summary>
    EngineBroken,
    /// <summary>The chosen browser does not let other programs read its cookies, or has none.</summary>
    CookiesUnreadable,
    /// <summary>A playlist or profile link, not one video.</summary>
    Playlist,
}

/// <summary>Turns yt-dlp / ffmpeg error text into a typed code. Only codes we recognise get a specific message. First match wins.</summary>
public static class ErrorClassifier
{
    private static readonly (ErrorCode Code, string[] Needles)[] Rules =
    [
        (ErrorCode.CookiesUnreadable, ["Failed to decrypt with DPAPI", "cookies database in", "Could not copy Chrome cookie database", "failed to load cookies"]),
        (ErrorCode.NoAudio, ["unable to obtain file audio codec"]), // ffprobe found no sound track to turn into audio
        (ErrorCode.DiskFull, ["No space left on device", "Errno 28", "not enough space on the disk", "There is not enough space"]),
        (ErrorCode.SaveDenied, ["Errno 13", "Permission denied", "WinError 5]", "WinError 32]", "Access is denied", "unable to open for writing", "unable to create directory"]),
        (ErrorCode.EngineMissing, ["ffmpeg not found", "ffprobe not found", "ffprobe and ffmpeg not found", "ffmpeg is not installed"]),
        (ErrorCode.EngineBroken, ["Failed to execute script", "Failed to load Python DLL", "PYI-"]),
        (ErrorCode.LoginRequired, ["confirm your age", "age-restricted", "inappropriate for some users"]),
        (ErrorCode.BotCheck, ["confirm you're not a bot", "confirm you’re not a bot", "Sign in to confirm"]),
        (ErrorCode.Private, ["Private video", "This video is private", "is private", "private account"]),
        (ErrorCode.Drm, ["DRM", "drm protected"]),
        (ErrorCode.GeoBlocked, ["IP address is blocked", "not available in your country", "geo restriction", "geo-restricted", "blocked it in your country", "available in your location"]),
        (ErrorCode.RateLimited, ["HTTP Error 429", "Too Many Requests", "try again later", "has been rate-limited"]),
        (ErrorCode.LoginRequired, ["login required", "Login required", "requires authentication", "log in", "Log in", "logged-in", "sign in", "Sign in", "--cookies", "account cookies"]),
        (ErrorCode.RateLimited, ["rate-limit", "rate limit"]),
        (ErrorCode.LiveNotSupported, ["This live event will begin", "Premieres in", "live event has not started", "is not currently live"]),
        (ErrorCode.Unsupported, ["Unsupported URL", "no suitable extractor"]),
        (ErrorCode.NoVideo, ["There is no video in this post", "There's no video in this"]),
        (ErrorCode.FormatMissing, ["No video formats found", "Requested format is not available", "Only images are available"]),
        (ErrorCode.Unavailable, ["Video unavailable", "has been removed", "This video is unavailable", "does not exist", "HTTP Error 404", "is not available", "isn't available", "isn’t available",
            "Video not available", "no longer available", "account associated with this video has been terminated", "currently unavailable"]),
        (ErrorCode.Expired, ["unable to download video data: HTTP Error 403", "unable to download video data: HTTP Error 410", "HTTP Error 410", "fragment 1 not found", "The downloaded file is empty"]),
        (ErrorCode.RateLimited, ["HTTP Error 403"]), // a page (not a stream) refused: the site is blocking requests for now
        (ErrorCode.SiteDown, ["HTTP Error 5"]),
        (ErrorCode.Network, ["timed out", "Timeout", "getaddrinfo failed", "Connection reset", "Connection aborted", "Connection broken", "Errno 11001", "Errno 11002", "WinError 100", "Network is unreachable",
            "Connection refused", "Remote end closed", "IncompleteRead", "SSL", "Failed to resolve", "Could not resolve", "Failed to perform, curl:", "more expected", "Giving up after"]),
        (ErrorCode.ProcessingFailed, ["Postprocessing:", "Preprocessing:", "Conversion failed", "Error opening output", "Invalid data found when processing"]),
        (ErrorCode.SiteChanged, ["Unable to extract", "Failed to parse JSON", "Unexpected response", "Cannot parse data", "please report this issue", "Traceback (most recent call last)"]),
        (ErrorCode.Network, ["Unable to download webpage", "Unable to download API page", "Unable to download JSON metadata"]),
    ];

    public static ErrorCode Classify(IEnumerable<string> lines)
    {
        var all = lines.ToList();
        // a warning (a cover picture that did not load, say) is not what stopped it
        var errors = all.Where(l => !l.StartsWith("WARNING", StringComparison.Ordinal)).Where(l => l.Contains("ERROR", StringComparison.Ordinal) || l.Contains("Error", StringComparison.Ordinal)).ToList();
        if (errors.Count == 0) errors = all;
        if (all.All(l => string.IsNullOrWhiteSpace(l) || l.StartsWith("WARNING", StringComparison.Ordinal))) return ErrorCode.EngineBroken; // it ended without a word: crashed or was stopped
        foreach (var (code, needles) in Rules)
            if (errors.Any(l => needles.Any(n => l.Contains(n, StringComparison.Ordinal)))) return code;
        return ErrorCode.Unknown;
    }

    /// <summary>Errors worth an automatic retry. Never disk-full, private, or anything the user must fix.</summary>
    public static bool IsTransient(ErrorCode c) => c is ErrorCode.Network or ErrorCode.RateLimited or ErrorCode.SiteDown;

    /// <summary>The site wants a signed-in user.</summary>
    public static bool NeedsSignIn(ErrorCode c) => c is ErrorCode.LoginRequired or ErrorCode.BotCheck or ErrorCode.Private;

    /// <summary>Errors a faulty engine release can cause (checked against the previous release before it is blamed).</summary>
    public static bool MayBeEngineFault(ErrorCode c) => c is ErrorCode.SiteChanged or ErrorCode.EngineBroken or ErrorCode.FormatMissing or ErrorCode.Unknown;

    public static string? LastErrorLine(IEnumerable<string> lines) =>
        lines.LastOrDefault(l => l.StartsWith("ERROR", StringComparison.Ordinal))?.Replace("ERROR: ", "", StringComparison.Ordinal);
}
