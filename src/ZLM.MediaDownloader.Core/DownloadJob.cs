using System.Text;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.Core;

public enum JobStatus { Queued, Downloading, Processing, Paused, Interrupted, Completed, Skipped, Failed, Cancelled }

/// <summary>One download. Observable so any UI can bind to it; contains no UI types.</summary>
public sealed partial class DownloadJob : ObservableObject
{
    public long Id { get; set; }
    public required DownloadRequest Request { get; set; }
    public string Url => Request.Url;
    public Platform Platform => Platform.Detect(Request.Url);
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    [ObservableProperty] public partial string? Title { get; set; }
    [ObservableProperty] public partial string? Uploader { get; set; }
    [ObservableProperty] public partial string? ThumbnailUrl { get; set; }
    [ObservableProperty] public partial double? Duration { get; set; }
    [ObservableProperty] public partial string? MediaId { get; set; }
    [ObservableProperty] public partial string? FormatLabel { get; set; }
    [ObservableProperty] public partial string? PlaylistTitle { get; set; }
    [ObservableProperty] public partial int? PlaylistIndex { get; set; }
    [ObservableProperty] public partial JobStatus Status { get; set; } = JobStatus.Queued;
    [ObservableProperty] public partial string? Stage { get; set; }
    [ObservableProperty] public partial long? TotalBytes { get; set; }
    [ObservableProperty] public partial bool TotalIsEstimate { get; set; }
    [ObservableProperty] public partial long DownloadedBytes { get; set; }
    [ObservableProperty] public partial double? Speed { get; set; }
    [ObservableProperty] public partial int? Eta { get; set; }
    [ObservableProperty] public partial double? Percent { get; set; }
    /// <summary>A set: how many of the items this run was asked for are saved.</summary>
    [ObservableProperty] public partial int ItemsDone { get; set; }
    [ObservableProperty] public partial string? OutputPath { get; set; }
    /// <summary><see cref="DownloadOutcome.NotCleaned"/></summary>
    [ObservableProperty] public partial bool NotCleaned { get; set; }
    /// <summary>The connection or the site failed and the download is waiting to go on by itself.</summary>
    [ObservableProperty] public partial bool Waiting { get; set; }
    [ObservableProperty] public partial ErrorCode Error { get; set; }
    [ObservableProperty] public partial string? ErrorText { get; set; }
    /// <summary>Where it stopped, when it failed.</summary>
    public FailStage FailedAt { get; set; }
    /// <summary>The download that took its place when the user tried again.</summary>
    public DownloadJob? RetriedAs { get; set; }
    [ObservableProperty] public partial int Attempts { get; set; }
    [ObservableProperty] public partial int QueuePosition { get; set; }
    [ObservableProperty] public partial DateTimeOffset? CompletedAt { get; set; }

    public bool IsActive => Status is JobStatus.Downloading or JobStatus.Processing;
    public bool IsFinished => Status is JobStatus.Completed or JobStatus.Skipped or JobStatus.Failed or JobStatus.Cancelled;
    public bool CanResume => Status is JobStatus.Paused or JobStatus.Interrupted or JobStatus.Failed or JobStatus.Cancelled;

    partial void OnStatusChanged(JobStatus value)
    {
        OnPropertyChanged(nameof(IsActive));
        OnPropertyChanged(nameof(IsFinished));
        OnPropertyChanged(nameof(CanResume));
    }

    private readonly StringBuilder _log = new();
    private const int MaxLog = 200_000;

    public string Log { get { lock (_log) return _log.ToString(); } }

    public void AppendLog(string line)
    {
        lock (_log)
        {
            if (_log.Length > MaxLog) _log.Remove(0, _log.Length - MaxLog / 2);
            _log.AppendLine(line);
        }
        OnPropertyChanged(nameof(Log));
    }

    /// <summary>Re-read every bound property (after a language change).</summary>
    public void Refresh() => OnPropertyChanged(string.Empty);

    public static DownloadRequest RequestFromJson(string json) => JsonSerializer.Deserialize<DownloadRequest>(json)!;
}
