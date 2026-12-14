namespace ZLM.MediaDownloader.Engines.YtDlp;

/// <summary>
/// Power-user yt-dlp options. Plain data (persisted with each job, reusable by the bot). Every field maps to one
/// documented yt-dlp option; <see cref="YtDlpArguments"/> turns them into list arguments, never a shell string.
/// </summary>
public sealed record AdvancedOptions
{
    /// <summary>SponsorBlock categories to cut out, e.g. "sponsor,selfpromo" (--sponsorblock-remove).</summary>
    public string? SponsorBlockRemove { get; init; }
    /// <summary>SponsorBlock categories to mark as chapters (--sponsorblock-mark).</summary>
    public string? SponsorBlockMark { get; init; }
    public double? SleepRequests { get; init; }          // --sleep-requests
    public int? SleepMin { get; init; }                  // --sleep-interval
    public int? SleepMax { get; init; }                  // --max-sleep-interval
    /// <summary>One "Name: value" per line (--add-header). Values are hidden in logs.</summary>
    public string? Headers { get; init; }
    public bool RestrictFilenames { get; init; }         // --restrict-filenames
    public int? TrimFilenames { get; init; }             // --trim-filenames
    public bool NoPart { get; init; }                    // --no-part
    public bool UseServerMtime { get; init; }            // --mtime / --no-mtime
    public bool WriteInfoJson { get; init; }             // --write-info-json
    public bool WriteDescription { get; init; }          // --write-description
    public bool WriteComments { get; init; }             // --write-comments
    public string FixupPolicy { get; init; } = "detect_or_warn"; // --fixup
    /// <summary>e.g. "ffmpeg:-threads 2" (--postprocessor-args).</summary>
    public string? PostprocessorArgs { get; init; }
    public int? SocketTimeout { get; init; }             // --socket-timeout
    public int? FileAccessRetries { get; init; }         // --file-access-retries
    public int? ExtractorRetries { get; init; }          // --extractor-retries
    public bool SplitChapters { get; init; }             // --split-chapters
    /// <summary>One "extractor:key=value" per line (--extractor-args).</summary>
    public string? ExtractorArgs { get; init; }
    /// <summary>Extra yt-dlp options typed by the user. Split like a command line, passed as a list; see <see cref="YtDlpArguments.Blocked"/>.</summary>
    public string? CustomArgs { get; init; }
    /// <summary>Adds --verbose (a one-off "restart with full log").</summary>
    public bool Verbose { get; init; }
}
