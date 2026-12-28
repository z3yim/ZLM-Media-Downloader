using System.Diagnostics;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.App.ViewModels;
using ZLM.MediaDownloader.Engines;
using ZLM.MediaDownloader.Engines.Engines;
using ZLM.MediaDownloader.Engines.YtDlp;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App;

/// <summary>Composition root: one instance of each service for the whole app.</summary>
public static class Services
{
    public static AppPaths Paths { get; private set; } = null!;
    public static SettingsStore Settings { get; private set; } = null!;
    public static HttpClient Http { get; } = new() { Timeout = TimeSpan.FromMinutes(30) };
    public static EngineManager Engines { get; private set; } = null!;
    public static MediaEngines Media { get; private set; } = null!;
    public static PostDownloader Posts { get; private set; } = null!;
    public static MemoryJobStore Store { get; private set; } = null!;
    public static DownloadQueue Queue { get; private set; } = null!;
    public static UpdateService Updates { get; private set; } = null!;
    public static CacheManager Cache { get; private set; } = null!;

    public static AppSettings S => Settings.Current;

    public static void Init()
    {
        Paths = new AppPaths();
        Settings = new SettingsStore(Paths);
        Settings.Load();
        var told = false;
        Settings.SaveFailed += e =>
        {
            FileLog.Error("Settings not saved", e);
            if (told) return;
            told = true;
            Application.Current.Dispatcher.BeginInvoke(() => Ui.Error(Loc.F("err.settings", e.Message)));
        };
        Cache = new CacheManager(Paths);
        Cache.CleanAll(); // leftovers of the last session, also after a crash
        FileLog.Init(Paths.Logs);
        Migrate();
        Engines = new EngineManager(Paths, Http) { YtDlpChannel = S.YtDlpChannel, YtDlpPinnedTag = S.YtDlpPinnedTag, MayInstall = () => S.AutoUpdateEngines };
        Media = new MediaEngines(new YtDlpClient(Engines, Paths, Http)); // an alternative engine would be named here, after it
        Posts = new PostDownloader(DownloadAsync, (r, ct) => Media.AnalyzeAsync(r.Url, ct, r.Proxy, r.ForceIpVersion, r.CookiesFromBrowser), ThumbLoader.ClientFor, Path.Combine(Paths.Temp, "downloads"));
        Store = new MemoryJobStore();
        Updates = new UpdateService(Http, AppInfo.UpdateRepository);
        Engines.Recover(); // an engine update that a power loss cut short
        Engines.RolledBack += (id, tag) => FileLog.Error($"Engine {id} {tag} proved faulty; the previous version is back");
        Engines.Repaired += (id, from) => FileLog.Info($"Engine {id} was damaged or missing; repaired from {from}");
        Queue = new DownloadQueue(RunAsync, Store, () => Settings.Current, a => Application.Current.Dispatcher.BeginInvoke(a));
        Settings.Changed += s => { Engines.YtDlpChannel = s.YtDlpChannel; Engines.YtDlpPinnedTag = s.YtDlpPinnedTag; Queue.Pump(); };
    }

    private static async Task<DownloadOutcome> RunAsync(DownloadRequest r, IProgress<DownloadProgress> progress, Action<StageInfo> stage, Action<string> log, CancellationToken ct)
    {
        var o = await Posts.RunAsync(r, progress, stage, log, ct).ConfigureAwait(false);
        if (!o.Success && r.Kind is DownloadKind.Photo or DownloadKind.Set)
            FileLog.Info($"{r.Kind} not saved whole ({Platform.Detect(r.Url).Id}, {o.Error}, {o.Left?.Count ?? 1} left): {UrlText.HideLinks(o.ErrorText ?? "")}");
        return o;
    }

    /// <summary>A download; when the site asks for a sign-in on the way and the user has one for it, once more with it.</summary>
    private static async Task<DownloadOutcome> DownloadAsync(DownloadRequest r, IProgress<DownloadProgress> progress, Action<StageInfo> stage, Action<string> log, CancellationToken ct)
    {
        var o = await Media.DownloadAsync(r, progress, stage, log, ct).ConfigureAwait(false);
        if (!o.Success && !o.Skipped)
        {
            FileLog.Info($"Download failed ({Platform.Detect(r.Url).Id}, {o.Error}): {UrlText.HideLinks(o.ErrorText ?? "")}");
            EngineCare.Current.CheckAfter(o.Error);
            if (r.CookiesFromBrowser is null && ErrorClassifier.NeedsSignIn(o.Error) && SiteSignIn.Ask(Platform.Detect(r.Url).Id) is { } session)
                return await Media.DownloadAsync(r with { CookiesFromBrowser = session, InfoJsonPath = null }, progress, stage, log, ct).ConfigureAwait(false);
        }
        return o;
    }

    /// <summary>
    /// Version 2 is the single-screen app: highest quality by default, and options from the old pages
    /// that no longer have a place (advanced yt-dlp options, before/after programs, tray, clipboard watch) switched off.
    /// Version 3 has one design: the old choice (Aurora, Mica or Studio) leaves the file; everything else stays as it was.
    /// </summary>
    private static void Migrate()
    {
        if (S.UiVersion >= 3) return;
        if (S.UiVersion == 2) { Save(s => s with { UiVersion = 3 }); return; }
        Save(s => s with
        {
            UiVersion = 3, DefaultMaxHeight = null, DefaultKind = DownloadKind.VideoAudio,
            DefaultContainer = s.DefaultContainer is "mp4" or "mkv" ? s.DefaultContainer : "mp4",
            DefaultAudioFormat = s.DefaultAudioFormat is "mp3" or "m4a" or "flac" or "wav" ? s.DefaultAudioFormat : "mp3",
            ShowAdvanced = false, BeforeProgram = null, AfterProgram = null, MinimizeToTray = false, ClipboardMonitor = false,
        });
    }

    public static void Save(Func<AppSettings, AppSettings> change) => Settings.Save(change(Settings.Current));
}

public static class Ui
{
    public static bool Confirm(string text) => Message(text, ask: true);

    public static void Info(string text) => Message(text, ask: false);

    public static void Error(string text) => Message(text, ask: false);

    // Our own window instead of MessageBox: it follows the theme and language direction (MessageBox stays light, always takes focus)
    private static bool Message(string text, bool ask)
    {
        var w = Views.DialogKit.Make(AppInfo.Name, 440);
        var ok = Views.DialogKit.Button(Loc.T(ask ? "common.yes" : "common.ok"), primary: true);
        ok.Click += (_, _) => w.DialogResult = true;
        System.Windows.Automation.AutomationProperties.SetAutomationId(ok, "MsgOk");
        var buttons = new List<System.Windows.Controls.Button> { ok };
        if (ask)
        {
            var no = Views.DialogKit.Button(Loc.T("common.no"));
            no.IsCancel = no.IsDefault = true; // like the old MessageBox: Enter and Esc mean No
            System.Windows.Automation.AutomationProperties.SetAutomationId(no, "MsgNo");
            buttons.Insert(0, no);
        }
        else ok.IsCancel = ok.IsDefault = true;
        w.Content = new System.Windows.Controls.StackPanel { Margin = new Thickness(20), Children = { Views.DialogKit.Text(text), Views.DialogKit.Buttons([.. buttons]) } };
        return w.ShowDialog() == true && ask;
    }

    public static void Open(string path)
    {
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException) { Error(Loc.F("err.open", e.Message)); }
    }

    public static void ShowInFolder(string? file)
    {
        if (file is null) return;
        if (File.Exists(file)) Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), $"/select,\"{file}\"") { UseShellExecute = false });
        else if (Directory.Exists(file)) Open(file);
        else if (Path.GetDirectoryName(file) is { } d && Directory.Exists(d)) Open(d);
    }

    public static string? PickFolder(string? start)
    {
        var d = new OpenFolderDialog { InitialDirectory = Directory.Exists(start) ? start : null };
        return d.ShowDialog(Application.Current.MainWindow) == true ? d.FolderName : null;
    }
}
