namespace ZLM.MediaDownloader.Engines.YtDlp;

/// <summary>One progress sample from yt-dlp. Null means the engine did not report the value.</summary>
public sealed record DownloadProgress(
    string Status,
    long? DownloadedBytes,
    long? TotalBytes,
    bool TotalIsEstimate,
    double? SpeedBytesPerSecond,
    int? EtaSeconds,
    string? MediaId)
{
    /// <summary>A set: how many of its items are saved.</summary>
    public int? ItemsDone { get; init; }

    /// <summary>0–100, or null when the total is unknown.</summary>
    public double? Percent { get => field ?? (TotalBytes is > 0 && DownloadedBytes is { } d ? Math.Min(100, d * 100.0 / TotalBytes.Value) : null); init; }
}
