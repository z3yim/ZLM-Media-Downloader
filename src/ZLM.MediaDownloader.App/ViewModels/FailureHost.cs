using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines.YtDlp;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App.ViewModels;

/// <summary>
/// What the screen and the popups share when something fails: the words, and the actions that help. Drawn by
/// Views/FailureCard.xaml in both. The commands run one at a time, so repeated clicks never start a second run.
/// </summary>
public abstract partial class FailureHost : ObservableObject
{
    [ObservableProperty] public partial Failure? Failure { get; set; }

    /// <summary>The link the failure is about.</summary>
    protected abstract string? FailedUrl { get; }
    /// <summary>Repeats only what failed (reading the link, or the download as it was asked for).</summary>
    protected abstract Task AgainAsync(string? browser);

    /// <summary>A set that was saved in part says which item is missing instead of the general words.</summary>
    protected virtual string? PartOfSet => null;

    private string Site => FailedUrl is { } u ? Platform.Detect(u).Id : "";
    public bool CanRetry => Failure is { CanRetry: true };
    public bool CanSignIn => Failure is { NeedsSignIn: true } && SiteSignIn.Sites.ContainsKey(Site);
    public bool CanRepair => Failure is { NeedsRepair: true };
    public bool CanOpenPage => Failure is { CanOpenPage: true } && FailedUrl is not null;
    /// <summary>The site asks for a sign-in only from this connection: signing in is one way on, not a condition.</summary>
    public bool SignInOptional => Failure is { Code: ErrorCode.BotCheck };
    public string? FailTitle => Failure is not { } f ? null : f.Code == ErrorCode.Cancelled ? Loc.T("ui.cancelled")
        : f.Code == ErrorCode.BotCheck ? Loc.F("fail.BotCheck", Platform.ById(Site).Name) : Loc.T("fail." + f.Stage);
    public string? FailText => Failure is { } f ? PartOfSet ?? WordsOf(f) : null;
    /// <summary>The engine's own words, only where ours cannot name the cause.</summary>
    public string? FailRaw => Failure is { } f && PartOfSet is null ? RawOf(f) : null;
    public string? SignInText => CanSignIn ? Loc.F("ui.signin", Platform.ById(Site).Name) + (SignInOptional ? $" ({Loc.T("ui.optional")})" : "") : null;
    /// <summary>The key that is lit: the first that helps.</summary>
    public string MainHelp => MustSignIn ? "SignIn" : CanRetry ? "Retry" : CanRepair ? "Repair" : "Page";
    /// <summary>Trying again comes second where the site shows nothing without a sign-in.</summary>
    public bool MustSignIn => CanSignIn && !SignInOptional;
    public bool RetryFirst => CanRetry && !MustSignIn;
    public bool RetryLast => CanRetry && MustSignIn;
    /// <summary>The folder is the cause, and it is chosen in the settings.</summary>
    public bool CanChooseFolder => Failure is { Code: ErrorCode.SaveDenied or ErrorCode.DiskFull };

    private static string WordsOf(Failure f) => f.Code == ErrorCode.Cancelled ? Loc.T("fail.cancelled")
        : Loc.T(f is { Stage: FailStage.Thumbnail, Code: ErrorCode.Unavailable } ? "err.nopicture" : "err." + (f.Code == ErrorCode.None ? ErrorCode.Unknown : f.Code));

    private static string? RawOf(Failure f) =>
        f is { Detail: { Length: > 0 } d, Code: ErrorCode.Unknown or ErrorCode.EngineBroken or ErrorCode.ProcessingFailed or ErrorCode.SaveDenied } ? d.Length > 220 ? d[..220] + "…" : d : null;

    /// <summary>Both in one text.</summary>
    protected static string TextOf(Failure f) => RawOf(f) is { } raw ? WordsOf(f) + "\n\u202A" + raw + "\u202C" : WordsOf(f); // its own direction, also in Arabic

    partial void OnFailureChanged(Failure? value) => Reword();

    /// <summary>After a new failure or a language change.</summary>
    protected void Reword()
    {
        OnPropertyChanged("");
    }

    [RelayCommand] private Task RetryAsync() => CanRetry ? AgainAsync(null) : Task.CompletedTask;

    [RelayCommand]
    private async Task SignInAsync()
    {
        if (!CanSignIn) return;
        var site = Site;
        if (Views.SignInDialog.Ask(site) && await Views.SignInWindow.SignInAsync(site)) await AgainAsync(null);
    }

    [RelayCommand]
    private async Task RepairAsync()
    {
        await EngineCare.Current.RepairCommand.ExecuteAsync(null);
        if (EngineCare.Ready && CanRepair) await AgainAsync(null);
    }

    /// <summary>A browser's own sign-in, for this link only.</summary>
    [RelayCommand] private Task BrowserAsync() => CanSignIn && Views.CookiesDialog.Ask() is { } browser ? AgainAsync(browser) : Task.CompletedTask;

    [RelayCommand] private void ChooseFolder() => (System.Windows.Application.Current.MainWindow as MainWindow)?.OpenSettings("downloads");
    [RelayCommand] private void CopyRaw() { if (FailRaw is { } raw) Ui.Copy(raw); }

    [RelayCommand] private void OpenPage() { if (FailedUrl is { } u) Ui.Open(YtDlpArguments.RequireHttpUrl(u).AbsoluteUri); }
}
