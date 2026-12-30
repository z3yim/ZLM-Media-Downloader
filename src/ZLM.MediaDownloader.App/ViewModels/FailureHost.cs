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
    public string? FailText => Failure is { } f ? PartOfSet ?? TextOf(f) : null;

    public static string TextOf(Failure f)
    {
        if (f.Code == ErrorCode.Cancelled) return Loc.T("fail.cancelled");
        var text = Loc.T(f is { Stage: FailStage.Thumbnail, Code: ErrorCode.Unavailable } ? "err.nopicture" : "err." + (f.Code == ErrorCode.None ? ErrorCode.Unknown : f.Code));
        // the engine's own words help only where ours cannot name the cause
        return f.Detail is { Length: > 0 } d && f.Code is ErrorCode.Unknown or ErrorCode.EngineBroken or ErrorCode.ProcessingFailed or ErrorCode.SaveDenied
            ? text + "\n\u202A" + (d.Length > 220 ? d[..220] + "…" : d) + "\u202C" : text; // its own direction, also in Arabic
    }

    partial void OnFailureChanged(Failure? value) => Reword();

    /// <summary>After a new failure or a language change.</summary>
    protected void Reword()
    {
        foreach (var p in new[] { nameof(CanRetry), nameof(CanSignIn), nameof(CanRepair), nameof(CanOpenPage), nameof(SignInOptional), nameof(FailTitle), nameof(FailText) }) OnPropertyChanged(p);
    }

    [RelayCommand] private Task RetryAsync() => CanRetry ? AgainAsync(null) : Task.CompletedTask;

    [RelayCommand]
    private async Task SignInAsync()
    {
        if (!CanSignIn) return;
        var site = Site;
        switch (Views.SignInDialog.Ask(site))
        {
            case "": if (await Views.SignInWindow.SignInAsync(site)) await AgainAsync(null); break;
            case { } browser: await AgainAsync(browser); break; // this link only
        }
    }

    [RelayCommand]
    private async Task RepairAsync()
    {
        await EngineCare.Current.RepairCommand.ExecuteAsync(null);
        if (EngineCare.Ready && CanRepair) await AgainAsync(null);
    }

    [RelayCommand] private void OpenPage() { if (FailedUrl is { } u) Ui.Open(YtDlpArguments.RequireHttpUrl(u).AbsoluteUri); }
}
