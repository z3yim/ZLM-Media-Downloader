using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines.Engines;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App.ViewModels;

/// <summary>
/// Keeps yt-dlp, FFmpeg/FFprobe and Deno working without an engine page: installs what is missing at start, updates daily
/// (never while downloading; neither when the user turned the automatic check off), and "Update and repair" reinstalls only what is missing, damaged or out of date.
/// Every download is checked against its published SHA-256 by <see cref="EngineManager"/>.
/// </summary>
public sealed partial class EngineCare : ObservableObject
{
    private static readonly EngineId[] All = [EngineId.YtDlp, EngineId.FFmpeg, EngineId.Deno];

    public EngineCare() { Describe(); Loc.Changed += Describe; }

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
    private async Task RepairAsync()
    {
        if (Services.Queue.ActiveCount > 0 && !Ui.Confirm(Loc.T("eng.confirmbusy"))) return;
        await RunAsync(updates: true);
    }

    /// <summary>At start, if the automatic check is on: install what is missing; once a day, when idle, take updates.</summary>
    public async Task AutoAsync()
    {
        var (install, check) = Services.S.AutoEngineWork(All.All(Services.Engines.IsReady), DateTimeOffset.UtcNow);
        if (install) await RunAsync(updates: false);
        if (!check || Services.Queue.ActiveCount > 0) return;
        Services.Save(x => x with { LastEngineCheck = DateTimeOffset.UtcNow });
        await RunAsync(updates: true, quiet: true);
    }

    private async Task RunAsync(bool updates, bool quiet = false)
    {
        if (Busy) return;
        Busy = true; Problem = null;
        try
        {
            foreach (var id in All)
            {
                var name = id == EngineId.FFmpeg ? "FFmpeg + FFprobe" : EngineManager.Name(id) == "deno" ? "Deno" : "yt-dlp";
                if (!quiet) Status = Loc.T("eng.checking");
                if (!await NeedsWorkAsync(id, updates)) continue;
                if (quiet && Services.Queue.ActiveCount > 0) return; // never swap an engine under a running download
                Status = Loc.F("eng.installing", name);
                Progress = 0;
                try
                {
                    var p = new InlineProgress<double>(v => Application.Current.Dispatcher.BeginInvoke(() => Progress = v * 100));
                    var installed = await Task.Run(() => Services.Engines.InstallAsync(id, p, CancellationToken.None));
                    FileLog.Info($"Engine {id} installed {installed.Tag} sha256={installed.Sha256}");
                }
                catch (Exception e) when (e is HttpRequestException or IOException or InvalidDataException or InvalidOperationException or TaskCanceledException or UnauthorizedAccessException)
                {
                    FileLog.Error($"Engine {id} install failed", e);
                    Problem = Loc.F("eng.failed", name, e.Message);
                }
            }
        }
        finally { Busy = false; Describe(); }
    }

    /// <summary>Missing, damaged (cannot report its version) or, when asked, older than the latest checked release.</summary>
    private static async Task<bool> NeedsWorkAsync(EngineId id, bool updates)
    {
        if (!Services.Engines.IsReady(id)) return true;
        try { await Services.Engines.ReadVersionAsync(id, null, CancellationToken.None); }
        catch (Exception e) when (e is InvalidDataException or System.ComponentModel.Win32Exception) { return true; }
        if (!updates) return false;
        var status = await Services.Engines.GetStatusAsync(id, checkOnline: true, CancellationToken.None);
        return status.UpdateAvailable;
    }
}
