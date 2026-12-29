namespace ZLM.MediaDownloader.Engines.YtDlp;

public enum DownloadKind { VideoAudio, VideoOnly, AudioOnly, Subtitles, Thumbnail, Photo, Set }

/// <summary>Everything one yt-dlp run needs. Plain data so the queue can persist it and the future bot can build it.</summary>
public sealed record DownloadRequest
{
    public required string Url { get; init; }
    public required string OutputDirectory { get; init; }
    public DownloadKind Kind { get; init; } = DownloadKind.VideoAudio;
    /// <summary>Exact yt-dlp format id picked by the user; null = best within <see cref="MaxHeight"/>.</summary>
    public string? FormatId { get; init; }
    public int? MaxHeight { get; init; }
    public string Container { get; init; } = "mp4";          // mp4 mkv webm mov
    public string AudioFormat { get; init; } = "mp3";        // best (keep) mp3 m4a aac opus ogg flac wav
    public string AudioQuality { get; init; } = "0";         // 0 best … 10 worst, or e.g. 320K
    /// <summary>Audio only: the finished file is saved without tags and pictures (<see cref="Audio.Mp3Zero"/>); none are fetched or added either.</summary>
    public bool CleanAudio { get; init; }
    public string? AudioLanguage { get; init; }
    public bool WriteSubtitles { get; init; }
    public bool AutoSubtitles { get; init; }
    public string SubtitleLanguages { get; init; } = "all,-live_chat";
    public string SubtitleFormat { get; init; } = "srt";     // srt vtt ass
    public bool EmbedSubtitles { get; init; }
    public bool EmbedMetadata { get; init; } = true;
    public bool EmbedThumbnail { get; init; } = true;
    public bool EmbedChapters { get; init; } = true;
    public bool NoPlaylist { get; init; } = true;
    public string? OutputTemplate { get; init; }
    public bool PreferNoWatermark { get; init; } = true;
    /// <summary>MP4 + H.264 + AAC for players without AV1/VP9/Opus (Windows Media Player Legacy): taken from the source when offered, else converted.</summary>
    public bool Compatible { get; init; }
    public string? RateLimit { get; init; }                  // e.g. 2M
    public int Retries { get; init; } = 10;
    public int FragmentConcurrency { get; init; } = 4;
    public string? Proxy { get; init; }
    public int? ForceIpVersion { get; init; }                // 4 or 6
    /// <summary>Browser to read cookies from. Only set after the user explicitly agreed for this download.</summary>
    public string? CookiesFromBrowser { get; init; }
    /// <summary>The alternative engine that read the link (<see cref="MediaInfo.Engine"/>); null = yt-dlp.</summary>
    public string? Engine { get; init; }
    public string? VideoPassword { get; init; }
    /// <summary>e.g. "*00:01:00-00:02:30" — download only a section.</summary>
    public string? Section { get; init; }
    /// <summary>YYYYMMDD: skip items uploaded before this date (channels and playlists).</summary>
    public string? DateAfter { get; init; }
    /// <summary>One item of a post with several (<see cref="MediaInfo.Item"/>); null = the whole link.</summary>
    public int? Item { get; init; }
    /// <summary><see cref="DownloadKind.Photo"/>: where the photo itself is.</summary>
    public string? PhotoUrl { get; init; }
    /// <summary><see cref="DownloadKind.Set"/>: one request for each item still to be saved, in the post's order. After a failure only what is left stays here.</summary>
    public IReadOnlyList<DownloadRequest> Set { get; init; } = [];
    /// <summary><see cref="DownloadKind.Set"/>: how many items the whole set has.</summary>
    public int SetSize { get; init; }
    public AdvancedOptions Advanced { get; init; } = new();
    /// <summary>
    /// yt-dlp JSON saved by the analysis (app temp folder): the download starts from it (--load-info-json) instead of reading
    /// the site again. Same formats, same choice. Ignored when the file is gone; if the run fails, it runs again from the link.
    /// </summary>
    public string? InfoJsonPath { get; init; }
}
