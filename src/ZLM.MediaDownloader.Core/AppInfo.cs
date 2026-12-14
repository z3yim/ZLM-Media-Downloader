namespace ZLM.MediaDownloader.Core;

public static class AppInfo
{
    public const string Name = "ZLM Media Downloader";
    public const string Publisher = "ZLM Software";
    public static readonly Version Version = typeof(AppInfo).Assembly.GetName().Version ?? new Version(1, 0, 0);

    /// <summary>"owner/repo" of the public GitHub repository whose latest release is offered as an update.</summary>
    public const string UpdateRepository = "z3yim/ZLM-Media-Downloader";
}
