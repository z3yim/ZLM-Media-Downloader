using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines.Engines;
using ZLM.MediaDownloader.Engines.YtDlp;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App.ViewModels;

/// <summary>
/// Keeps yt-dlp, FFmpeg/FFprobe and Deno working without an engine page: installs what is missing at start, looks for updates
/// once a day while the app runs (neither when the user turned the automatic check off), and "Update and repair" reinstalls
/// only what is missing, damaged or out of date. <see cref="EngineManager"/> checks every file and swaps it in only while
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
        _hourly.Tick += (_, _) => _ = CheckDailyAsync();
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
    private Task RepairAsync() => RunAsync(updates: true);

    /// <summary>At start, if the automatic check is on: what is missing at once; updates a little later, so they never slow the start or the first link.</summary>
    public async Task AutoAsync()
    {
        _hourly.Start(); // the app may stay next to the clock for days
        if (Services.S.AutoEngineWork(All.All(Services.Engines.IsReady), DateTimeOffset.UtcNow).InstallMissing) await RunAsync(updates: false);
        await Task.Delay(TimeSpan.FromSeconds(20));
        await CheckDailyAsync();
    }

    private async Task CheckDailyAsync()
    {
        if (App.Exiting || Busy || Services.Queue.ActiveCount > 0) return; // the next hour will do
        if (Services.S.AutoEngineWork(true, DateTimeOffset.UtcNow).CheckUpdates) await RunAsync(updates: true, quiet: true);
    }

    private DateTime _lastSoon;

    /// <summary>After a failure (any thread): when a site changed its pages or refuses the engine, or an engine stopped working, an update is the usual cure. Looked for at most once an hour.</summary>
    public void CheckAfter(ErrorCode failure)
    {
        if (failure is not (ErrorCode.SiteChanged or ErrorCode.EngineBroken or ErrorCode.FormatMissing or ErrorCode.BotCheck)) return;
        Application.Current.Dispatcher.BeginInvoke(() =>
        {
            var hourAgo = DateTime.UtcNow.AddHours(-1);
            if (Busy || !Services.S.AutoUpdateEngines || _lastSoon > hourAgo || Services.S.LastEngineCheck > hourAgo) return;
            _lastSoon = DateTime.UtcNow;
            _ = RunAsync(updates: true, quiet: true);
        });
    }

    /// <summary>Waits while the engines are being installed (first start), and starts that if it may.</summary>
    public async Task EnsureReadyAsync(CancellationToken ct)
    {
        if (Ready) return;
        if (!Busy && Services.S.AutoUpdateEngines) _ = RunAsync(updates: false);
        while (!Ready && Busy) await Task.Delay(250, ct);
    }

    private async Task RunAsync(bool updates, bool quiet = false)
    {
        if (Busy) return;
        Busy = true; Problem = null;
        try
        {
            var online = true;
            foreach (var id in All)
            {
                var name = id == EngineId.FFmpeg ? "FFmpeg + FFprobe" : EngineManager.Name(id) == "deno" ? "Deno" : "yt-dlp";
                if (!quiet) Status = Loc.T("eng.checking");
                var (work, reached) = await NeedsWorkAsync(id, updates, quiet);
                online &= reached;
                if (!work) continue;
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
                }
                catch (Exception e) when (e is HttpRequestException or IOException or InvalidDataException or InvalidOperationException or TaskCanceledException or UnauthorizedAccessException)
                {
                    FileLog.Error($"Engine {id} install failed", e);
                    Problem = Loc.F("eng.failed", name, e.Message);
                    online = false; // the working engine stays; tried again within the hour
                }
            }
            if (updates && online) Services.Save(x => x with { LastEngineCheck = DateTimeOffset.UtcNow });
            else if (updates && Problem is null && !quiet) Problem = Loc.T("eng.offlinemsg");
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
        // FFmpeg's only official builds here are daily ones (200 MB) that bring the app nothing new from one day to the next
        if (quiet && id == EngineId.FFmpeg && Services.Engines.GetInstalled(id)?.Published > DateTimeOffset.UtcNow.AddDays(-30)) return (false, true);
        var status = await Services.Engines.GetStatusAsync(id, checkOnline: true, CancellationToken.None);
        return (status.UpdateAvailable, status.Error is null);
    }
}
