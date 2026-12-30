using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.Core;

/// <summary>What the app was doing when it failed. The order is the order of the work.</summary>
public enum FailStage { Link, Read, Start, Video, Audio, Merge, Convert, Save, Engine, Photo, Set, Thumbnail }

/// <summary>
/// The one description of a failure, for every site, the main screen and the popup: what was being done, why it
/// stopped, and which actions really help. Windows only draw it.
/// </summary>
public sealed record Failure(FailStage Stage, ErrorCode Code, string? Detail = null)
{
    /// <summary>Trying the same thing again can work, now or once its cause is gone. False = the media itself says no.</summary>
    public bool CanRetry => Code is not (ErrorCode.Unavailable or ErrorCode.Unsupported or ErrorCode.Drm or ErrorCode.InvalidUrl
        or ErrorCode.NoVideo or ErrorCode.NoAudio or ErrorCode.Playlist);

    public bool NeedsSignIn => ErrorClassifier.NeedsSignIn(Code) || Code == ErrorCode.CookiesUnreadable;

    /// <summary>An engine is missing, damaged or behind the site: "Update and repair" is the cure, then the same thing again.</summary>
    public bool NeedsRepair => Stage != FailStage.Thumbnail && Code is ErrorCode.EngineMissing or ErrorCode.EngineBroken or ErrorCode.SiteChanged;

    /// <summary>Nothing to repeat: the page in the browser shows whether the post is still there.</summary>
    public bool CanOpenPage => !CanRetry && Code is not (ErrorCode.InvalidUrl or ErrorCode.Unsupported);

    /// <summary>Where a download stopped, from what its engine last reported.</summary>
    public static FailStage StageOf(DownloadKind kind, string? step, long bytes, ErrorCode code) => code switch
    {
        ErrorCode.EngineMissing or ErrorCode.EngineBroken => FailStage.Engine,
        ErrorCode.SaveDenied or ErrorCode.DiskFull or ErrorCode.FileMissing => FailStage.Save,
        _ when kind == DownloadKind.Photo => FailStage.Photo,
        _ when kind == DownloadKind.Set => FailStage.Set,
        _ when kind == DownloadKind.Thumbnail => FailStage.Thumbnail,
        _ => step switch
        {
            "Merger" => FailStage.Merge,
            "MoveFiles" => FailStage.Save,
            not null => FailStage.Convert,
            _ when bytes > 0 => kind == DownloadKind.AudioOnly ? FailStage.Audio : FailStage.Video,
            _ => FailStage.Start,
        },
    };
}
