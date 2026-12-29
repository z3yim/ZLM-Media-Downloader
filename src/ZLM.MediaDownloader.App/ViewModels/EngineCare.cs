using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines.Engines;
using ZLM.MediaDownloader.Engines.YtDlp;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App.ViewModels;

/// <summary>
/// Keeps yt-dlp, FFmpeg/FFprobe and Deno working without an engine page: installs what is missing at start, looks for each
/// engine's updates on its own schedule, once a day while the app runs (neither when the user turned the automatic check off),
/// and "Update and repair" reinstalls only what is missing, damaged or out of date. <see cref="EngineManager"/> checks every file and swaps it in only while
/// nothing is being read or downloaded.
/// </summary>
public sealed partial class EngineCare : ObservableObject
{
    private static readonly EngineId[] All = [EngineId.YtDlp, EngineId.FFmpeg, EngineId.Deno];

    /// <summary>The app's one instance (created with the main view model).</summary>
    public static EngineCare Current { get; private set; } = null!;
    private readonly System.Windows.Threading.DispatcherTimer _hourly = new() { Interval = TimeSpan.FromHours(1) };

    public EngineCare()
    {
        Current = this;
        Describe();
        Loc.Changed += Describe;
        _hourly.Tick += (_, _) => _ = CheckDueAsync();
    }

    [ObservableProperty] public partial bool Busy { get; set; }
    [ObservableProperty] public partial double Progress { get; set; }
    [ObservableProperty] public partial string Status { get; set; } = "";
    [ObservableProperty] public partial bool Healthy { get; set; }
    [ObservableProperty] public partial string? Problem { get; set; }

    /// <summary>yt-dlp and FFmpeg are required; Deno only helps YouTube.</summary>
    public static bool Ready => Services.Engines.IsReady(EngineId.YtDlp) && Services.Engines.IsReady(EngineId.FFmpeg);

    private void Describe()
    {
        if (Busy) return;
        Healthy = All.All(Services.Engines.IsReady);
        Status = Problem ?? Loc.T(Healthy ? "eng.allok" : "eng.needrepair");
    }

    [RelayCommand]
    private Task RepairAsync() => RunAsync(All, updates: true);

    /// <summary>At start, if the automatic check is on: what is missing at once; updates a little later, so they never slow the start or the first link. <paramref name="later"/>: at sign-in Windows and the user's programs come first.</summary>
    public async Task AutoAsync(bool later)
    {
        _hourly.Start(); // the app may stay next to the clock for days
        if (later) await Task.Delay(TimeSpan.FromMinutes(1));
        if (Services.S.AutoUpdateEngines && !All.All(Services.Engines.IsReady)) await RunAsync(All, updates: false);
        await Task.Delay(TimeSpan.FromSeconds(20));
        await CheckDueAsync();
    }

    private async Task CheckDueAsync()
    {
        if (App.Exiting || Busy || Services.Queue.ActiveCount > 0) return; // the next hour will do
        var due = All.Where(id => Services.S.EngineIsDue(EngineManager.Name(id), DateTimeOffset.UtcNow)).ToArray();
        if (due.Length > 0) await RunAsync(due, updates: true, quiet: true);
    }

    private DateTime _lastSoon;

    /// <summary>After a failure (any thread): when a site changed its pages or refuses the engine, or an engine stopped working, an update is the usual cure. Looked for at most once an hour.</summary>
    public void CheckAfter(ErrorCode failure)
    {
        if (failure is not (ErrorCode.SiteChanged or ErrorCode.EngineBroken or ErrorCode.FormatMissing or ErrorCode.BotCheck)) return;
        Application.Current.Dispatcher.BeginInvoke(() =>
        {
            var hourAgo = DateTime.UtcNow.AddHours(-1);
            if (Busy || !Services.S.AutoUpdateEngines || _lastSoon > hourAgo || Services.S.CheckOf(EngineManager.Name(EngineId.YtDlp)).Checked > hourAgo) return;
            _lastSoon = DateTime.UtcNow;
            _ = RunAsync(All, updates: true, quiet: true);
        });
    }

    /// <summary>Waits while the engines are being installed (first start), and starts that if it may.</summary>
    public async Task EnsureReadyAsync(CancellationToken ct)
    {
        if (Ready) return;
        if (!Busy && Services.S.AutoUpdateEngines) _ = RunAsync(All, updates: false);
        while (!Ready && Busy) await Task.Delay(250, ct);
    }

    private async Task RunAsync(EngineId[] engines, bool updates, bool quiet = false)
    {
        if (Busy) return;
        Busy = true; Problem = null;
        try
        {
            var online = true;
            foreach (var id in engines)
            {
                var name = id == EngineId.FFmpeg ? "FFmpeg + FFprobe" : EngineManager.Name(id) == "deno" ? "Deno" : "yt-dlp";
                if (!quiet) Status = Loc.T("eng.checking");
                var (work, reached) = await NeedsWorkAsync(id, updates, quiet);
                if (!work) { Note(id, reached); continue; }
                if (quiet && Services.Queue.ActiveCount > 0) return; // leave the connection to the download; later
                Status = Loc.F("eng.installing", name);
                Progress = 0;
                try
                {
                    var p = new InlineProgress<double>(v => Application.Current.Dispatcher.BeginInvoke(() =>
                    {
                        Progress = v * 100;
                        if (v >= 1) Status = Loc.F("eng.verifying", name); // checked, tried out, then swapped in when nothing uses it
                    }));
                    var installed = await Task.Run(() => Services.Engines.InstallAsync(id, p, CancellationToken.None));
                    FileLog.Info($"Engine {id} installed {installed.Tag} sha256={installed.Sha256}");
                    Note(id, reached: true);
                }
                catch (Exception e) when (e is HttpRequestException or IOException or InvalidDataException or InvalidOperationException or TaskCanceledException or UnauthorizedAccessException)
                {
                    FileLog.Error($"Engine {id} install failed", e);
                    if (!quiet || !Services.Engines.IsReady(id)) Problem = Loc.F("eng.failed", name, e.Message); // the working engine stays: nothing the user has to know
                    Note(id, reached: false);
                }
            }
            if (!online && Problem is null && !quiet) Problem = Loc.T("eng.offlinemsg");

            // each engine's own time: one that cannot be reached waits longer and longer, the others are not held up
            void Note(EngineId id, bool reached)
            {
                online &= reached;
                if (updates) Services.Save(x => x.WithEngineCheck(EngineManager.Name(id), reached, DateTimeOffset.UtcNow));
            }
        }
        finally { Busy = false; Describe(); }
    }

    /// <summary>Missing, damaged (cannot do its self-test) or, when asked, older than the latest checked release.</summary>
    private static async Task<(bool Work, bool Reached)> NeedsWorkAsync(EngineId id, bool updates, bool quiet)
    {
        if (!Services.Engines.IsReady(id)) return (true, true);
        try { await Task.Run(() => Services.Engines.SelfTestAsync(id, null, CancellationToken.None)); }
        catch (Exception e) when (e is InvalidDataException or System.ComponentModel.Win32Exception) { return (true, true); }
        if (!updates) return (false, true);
        var status = await Services.Engines.GetStatusAsync(id, checkOnline: true, CancellationToken.None);
        // FFmpeg's only official builds here are daily ones (200 MB) that bring the app nothing new from one day to the next: by itself at most once a week
        var wait = quiet && id == EngineId.FFmpeg && Services.Engines.InstalledAt(id) > DateTimeOffset.UtcNow.AddDays(-7);
        return (status.UpdateAvailable && !wait, status.Error is null);
    }
}
