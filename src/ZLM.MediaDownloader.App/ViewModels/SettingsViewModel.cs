using System.ComponentModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App.ViewModels;

public sealed record Choice<TValue>(string LabelKey, TValue Value, string? Text = null)
{
    public string Label => Text ?? Loc.T(LabelKey);
    public override string ToString() => Label;
}

/// <summary>One site in Settings: signed in or not, and the one action that changes it.</summary>
public sealed partial class SiteRow : ObservableObject
{
    public SiteRow(string site)
    {
        Site = site;
        SiteSignIn.Changed += Refresh;
        Loc.Changed += Refresh;
    }

    public string Site { get; }
    public string Id => "SignIn_" + Site;
    public string Name => Platform.ById(Site).Name;
    public bool SignedIn => SiteSignIn.Has(Site);
    public string State => Loc.T(SiteSignIn.Has(Site) ? "signin.yes" : "signin.no");
    public string Action => Loc.T(SiteSignIn.Has(Site) ? "signin.out" : "signin.in");
    public string ActionName => Action + ", " + Name;
    private void Refresh() => OnPropertyChanged("");

    [RelayCommand]
    private async Task SwitchAsync()
    {
        if (SiteSignIn.Has(Site)) SiteSignIn.SignOut(Site);
        else if (Views.SignInDialog.Ask(Site, ownOnly: true) is not null) await Views.SignInWindow.SignInAsync(Site);
    }
}

/// <summary>The settings sheet behind the gear. Every change is saved and applied at once; there is no Save button.</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private bool _loading;

    public SettingsViewModel()
    {
        Load(Services.S);
        PropertyChanged += OnChanged;
        SiteSignIn.Changed += TellNow;
        Loc.Changed += () =>
        {
            // new choice objects, so the closed combo box shows the label in the new language too
            _loading = true;
            var keep = Height.Value;
            Heights = NewHeights();
            Height = Heights.First(h => h.Value == keep);
            _loading = false;
            OnPropertyChanged(nameof(VersionText));
            OnPropertyChanged(nameof(LegalText));
            TellNow();
        };
    }

    public IReadOnlyList<SiteRow> SignIns { get; } = [.. SiteSignIn.Sites.Keys.Select(s => new SiteRow(s))];
    [ObservableProperty] public partial IReadOnlyList<Choice<int?>> Heights { get; set; } = NewHeights();
    private static Choice<int?>[] NewHeights() =>
        [new("ui.q.best", null), new("", 2160, "2160p"), new("", 1440, "1440p"), new("", 1080, "1080p"), new("", 720, "720p"), new("", 480, "480p")];
    public static IReadOnlyList<string> VideoFormats { get; } = ["mp4", "mkv"];
    public static IReadOnlyList<string> AudioFormats { get; } = ["mp3", "m4a", "flac", "wav"];

    [ObservableProperty] public partial string Language { get; set; } = "en";
    [ObservableProperty] public partial string ThemeMode { get; set; } = "system";
    [ObservableProperty] public partial string Folder { get; set; } = "";
    [ObservableProperty] public partial Choice<int?> Height { get; set; } = null!;
    [ObservableProperty] public partial string VideoFormat { get; set; } = "mp4";
    [ObservableProperty] public partial bool Compatible { get; set; }
    [ObservableProperty] public partial string AudioFormat { get; set; } = "mp3";
    [ObservableProperty] public partial bool CleanAudio { get; set; }
    [ObservableProperty] public partial bool ShowAdvanced { get; set; }
    [ObservableProperty] public partial bool Detect { get; set; }
    [ObservableProperty] public partial bool ToTray { get; set; }

    /// <summary>Kept by Windows, not in the settings file (<see cref="WindowsStart"/>).</summary>
    public bool StartWithWindows
    {
        get => App.StartWithWindows.IsOn;
        set => System.Windows.Application.Current.Dispatcher.BeginInvoke(() => SetStart(value)); // after the switch has moved: a message may follow
    }

    private void SetStart(bool on)
    {
        try { App.StartWithWindows.Set(on); }
        catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException or IOException) { Ui.Error(Loc.F("err.startup", e.Message)); }
        TellStart();
        // switched off in Windows itself: only the user changes that, there
        if (on && App.StartWithWindows.OffInWindows && Ui.Confirm(Loc.T("set.startup.off"))) Ui.Open("ms-settings:startupapps");
    }

    public void TellStart() => OnPropertyChanged(nameof(StartWithWindows));

    [ObservableProperty] public partial bool NotifyFound { get; set; }
    [ObservableProperty] public partial bool NotifyDone { get; set; }
    [ObservableProperty] public partial bool NotifyFailed { get; set; }
    [ObservableProperty] public partial string? Proxy { get; set; }
    [ObservableProperty] public partial string? RateLimit { get; set; }
    [ObservableProperty] public partial string Template { get; set; } = "";
    [ObservableProperty] public partial bool EmbedMetadata { get; set; }
    [ObservableProperty] public partial bool EmbedThumbnail { get; set; }
    [ObservableProperty] public partial bool Nightly { get; set; }
    [ObservableProperty] public partial bool AutoEngines { get; set; }
    [ObservableProperty] public partial string? UpdateText { get; set; }
    [ObservableProperty] public partial bool IsCheckingUpdate { get; set; }

    public string VersionText => Loc.F("set.version", AppInfo.Version.ToString(3));

    // what each line of Settings says while it is closed
    public string GeneralNow => (Loc.IsRtl ? "العربية، " : "English, ") + Loc.T("set.theme." + ThemeMode);
    public string NoticesNow => Loc.T(new[] { Detect, NotifyFound, NotifyDone, NotifyFailed }.Distinct().ToArray() is [var all] ? all ? "set.now.on" : "set.now.off" : "set.now.some");
    public string SignInsNow => SignIns.Where(s => s.SignedIn).Select(s => s.Name).ToArray() is { Length: > 0 } sites ? string.Join(Loc.IsRtl ? "، " : ", ", sites) : Loc.T("signin.none");
    public string AdvancedNow
    {
        get
        {
            var d = new AppSettings();
            return Loc.T((Template, string.IsNullOrWhiteSpace(RateLimit), string.IsNullOrWhiteSpace(Proxy), EmbedMetadata, EmbedThumbnail, Nightly)
                == (d.FileNameTemplate, true, true, d.EmbedMetadata, d.EmbedThumbnail, false) ? "set.now.default" : "set.now.custom");
        }
    }
    public string FolderName => Path.GetFileName(Path.TrimEndingDirectorySeparator(Folder)) is { Length: > 0 } n ? n : Folder;
    public string HeightNow => Height.Label;
    private void TellNow() { foreach (var p in new[] { nameof(GeneralNow), nameof(HeightNow), nameof(NoticesNow), nameof(SignInsNow), nameof(AdvancedNow), nameof(FolderName) }) OnPropertyChanged(p); }

    private static readonly LegalInfo? LegalInfo = Legal.Load(Legal.Folder);
    public string LegalText => LegalInfo is { } l ? Loc.F("legal.version", l.TermsVersion, l.EffectiveDate) : Loc.T("legal.missing");
    [RelayCommand] private void OpenLegal(string doc) => Views.LegalDialogs.Show(doc);

    private void Load(AppSettings s)
    {
        _loading = true;
        Language = Loc.Language;
        ThemeMode = s.Theme;
        Folder = s.DownloadFolder;
        Height = Heights.FirstOrDefault(h => h.Value == s.DefaultMaxHeight) ?? Heights[0];
        VideoFormat = VideoFormats.Contains(s.DefaultContainer) ? s.DefaultContainer : "mp4";
        Compatible = s.VideoCompatible;
        AudioFormat = AudioFormats.Contains(s.DefaultAudioFormat) ? s.DefaultAudioFormat : "mp3";
        CleanAudio = s.CleanAudio;
        Detect = s.ClipboardMonitor; ToTray = s.MinimizeToTray; NotifyFound = s.NotifyFound; NotifyDone = s.NotifyDone; NotifyFailed = s.NotifyFailed;
        Proxy = s.Proxy; RateLimit = s.RateLimit; Template = s.FileNameTemplate;
        EmbedMetadata = s.EmbedMetadata; EmbedThumbnail = s.EmbedThumbnail; Nightly = s.YtDlpChannel == "nightly";
        AutoEngines = s.AutoUpdateEngines;
        _loading = false;
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_loading || e.PropertyName is nameof(UpdateText) or nameof(IsCheckingUpdate) or nameof(ShowAdvanced) or nameof(StartWithWindows)
            or nameof(GeneralNow) or nameof(HeightNow) or nameof(NoticesNow) or nameof(SignInsNow) or nameof(AdvancedNow) or nameof(FolderName) or "" or null) return;
        TellNow();
        var proxy = string.IsNullOrWhiteSpace(Proxy) ? null : Proxy.Trim();
        if (proxy is not null && !Uri.TryCreate(proxy, UriKind.Absolute, out _)) return; // keep typing; saved once it is a valid address
        Services.Save(s => s with
        {
            Language = Language, Theme = ThemeMode, DownloadFolder = Folder, DefaultMaxHeight = Height.Value,
            DefaultContainer = VideoFormat, VideoCompatible = Compatible, DefaultAudioFormat = AudioFormat, CleanAudio = CleanAudio, Proxy = proxy,
            ClipboardMonitor = Detect, MinimizeToTray = ToTray, NotifyFound = NotifyFound, NotifyDone = NotifyDone, NotifyFailed = NotifyFailed,
            RateLimit = string.IsNullOrWhiteSpace(RateLimit) ? null : RateLimit.Trim(),
            FileNameTemplate = Template, EmbedMetadata = EmbedMetadata, EmbedThumbnail = EmbedThumbnail, YtDlpChannel = Nightly ? "nightly" : "stable",
            AutoUpdateEngines = AutoEngines,
        });
        if (e.PropertyName == nameof(Language)) Loc.SetLanguage(Language);
        if (e.PropertyName is nameof(Language) or nameof(ThemeMode)) Theme.Apply(); // the text sizes follow the language
    }

    [RelayCommand] private void ChooseFolder() { if (Ui.PickFolder(Folder) is { } f) Folder = f; }
    [RelayCommand] private void ResetTemplate() => Template = Engines.YtDlp.YtDlpArguments.DefaultTemplate;

    [RelayCommand]
    private async Task CheckUpdateAsync()
    {
        if (!Services.Updates.IsConfigured) { UpdateText = Loc.T("upd.notconfigured"); return; }
        IsCheckingUpdate = true;
        try
        {
            var rel = await Services.Updates.CheckAsync(AppInfo.Version, CancellationToken.None);
            if (rel is null) { UpdateText = Loc.T("upd.latest"); return; }
            if (!Ui.Confirm(Loc.F("upd.available", rel.Tag))) return;
            UpdateText = Loc.T("upd.downloading");
            var file = await Services.Updates.DownloadAsync(rel, Path.Combine(Services.Paths.Temp, "updates"), null, CancellationToken.None);
            // closing for the update must not cancel a download or a conversion: the update waits for them
            while (Services.Queue.HasWork) { UpdateText = Loc.T("upd.waiting"); await Task.Delay(1000); }
            if (App.Exiting) return;
            // ZLMSTATE: Setup opens the app again afterwards, next to the clock or with its window, as it is now
            var state = System.Windows.Application.Current.MainWindow is MainWindow { InTray: true } ? "tray" : "window";
            Process.Start(new ProcessStartInfo(file) { UseShellExecute = false, ArgumentList = { "/SILENT", "/CLOSEAPPLICATIONS", "/RESTARTAPPLICATIONS", "/ZLMSTATE=" + state } });
            ((App)System.Windows.Application.Current).ExitApp(ask: false);
        }
        catch (Exception e) when (e is HttpRequestException or InvalidDataException or IOException or TaskCanceledException)
        {
            UpdateText = Loc.F("upd.failed", e.Message);
        }
        finally { IsCheckingUpdate = false; }
    }
}
