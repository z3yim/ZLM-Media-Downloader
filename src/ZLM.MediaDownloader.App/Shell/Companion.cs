using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using ZLM.MediaDownloader.App.ViewModels;
using ZLM.MediaDownloader.App.Views;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines.YtDlp;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// What works while the window is out of sight: copied links (Windows' clipboard listener, no polling), the icon in
/// the notification area and the app's own desktop popups. A copied link is read in the background and offered in a
/// popup above the taskbar, whether the window is open, minimized or hidden (also while Windows' Do not disturb is on:
/// the popup is the app's own window, not a Windows notification); when the window is open and free, the screen shows
/// it too. Nothing copied is stored: only the last link is held in memory, to skip copies of the same link.
/// </summary>
public sealed class Companion : IDisposable
{
    private const int WM_CLIPBOARDUPDATE = 0x031D;
    private const int MaxPopups = 4;
    private readonly MainWindow _win;
    private readonly MainViewModel _vm;
    private readonly HwndSource _source;
    private readonly Tray _tray;
    private readonly CancellationTokenSource _stop = new();
    private readonly List<Popup> _popups = [];       // oldest first, stacked from the taskbar up
    private readonly HashSet<long> _ours = [];       // downloads whose popup was closed while they ran
    private bool _listening;
    private string? _last;
    private DateTime _lastAt;
    /// <summary>Some apps report one copy two or three times; a link copied again after this is a new request.</summary>
    private static readonly TimeSpan SameCopy = TimeSpan.FromSeconds(2);
    private IntPtr _monitor;

    public Companion(MainWindow win, MainViewModel vm)
    {
        _win = win;
        _vm = vm;
        _source = HwndSource.FromHwnd(new WindowInteropHelper(win).EnsureHandle())!;
        _source.AddHook(Hook);
        _tray = new Tray(_source, () => _win.Bring(), Menu);
        Services.Settings.Changed += OnSettings;
        Services.Queue.JobFinished += OnFinished;
        Apply();
    }

    /// <summary>Minimized to the taskbar or hidden next to the clock.</summary>
    private bool OutOfSight => !_win.IsVisible || _win.WindowState == WindowState.Minimized;

    /// <summary>The window is open and its screen is not downloading: a copied link may be shown there.</summary>
    private bool ScreenFree => !App.Exiting && !OutOfSight && !_vm.Screen.IsBusy;

    private void OnSettings(AppSettings _) => _win.Dispatcher.BeginInvoke(Apply);
    private void OnFinished(DownloadJob j) => _win.Dispatcher.BeginInvoke(() => Finished(j));

    private void Apply()
    {
        if (App.Exiting) return;
        var s = Services.S;
        if (s.ClipboardMonitor != _listening)
        {
            _listening = s.ClipboardMonitor && AddClipboardFormatListener(_source.Handle);
            if (!s.ClipboardMonitor) { RemoveClipboardFormatListener(_source.Handle); _last = null; }
        }
        _tray.Visible = s.MinimizeToTray;
        if (!s.MinimizeToTray && !_win.IsVisible) _win.Bring(); // never leave the window hidden without its icon
    }

    private IReadOnlyList<Tray.Item?> Menu() =>
    [
        new(Loc.T("tray.open"), () => _win.Bring()),
        null,
        new(Loc.T("tray.detect"), () => _vm.Settings.Detect = !_vm.Settings.Detect, Services.S.ClipboardMonitor),
        new(Loc.T("ui.settings"), () => { _win.Bring(); _vm.ShowSettings = true; }),
        null,
        new(Loc.T("tray.exit"), () => ((App)Application.Current).ExitApp()),
    ];

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        if (msg == WM_CLIPBOARDUPDATE) _win.Dispatcher.BeginInvoke(OnClipboard);
        return IntPtr.Zero;
    }

    private async void OnClipboard()
    {
        if (!_listening || App.Exiting) return;
        var took = System.Diagnostics.Stopwatch.StartNew();
        string? text = null;
        for (var i = 0; i < 5 && text is null; i++)
        {
            try { text = Clipboard.ContainsText() ? Clipboard.GetText() : ""; } // pictures and files are not text: ignored
            catch (COMException) { await Task.Delay(30); } // the copying app still holds the clipboard
        }
        var url = UrlText.Copied(text);
        if (url is null) return;
        var now = DateTime.UtcNow;
        if (url == _last && now - _lastAt < SameCopy) return; // the same copy, reported again
        _last = url;
        _lastAt = now;
        var screen = _vm.Screen;
        if (url == screen.ShownLink || url == screen.Url.Trim() || _popups.Any(p => p.Vm.Url == url && !p.IsLeaving)) return; // already offered
        if (Services.S.NotifyFound) Find(url, took);
        else if (!screen.IsBusy) screen.TakeLink(url); // no popups: it waits on the screen
    }

    /// <summary>
    /// Shows the popup at once and reads the link behind it; the popup fills in when the link is read. Closing the popup
    /// (or a newer link pushing it out) stops the reading. A link read in the last minutes is not read again.
    /// </summary>
    private async void Find(string url, System.Diagnostics.Stopwatch took)
    {
        if (!EngineCare.Ready) return;
        var vm = new PopupViewModel(url);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
        var popup = Show(vm, cts);
        popup.ContentRendered += (_, _) => FileLog.Info($"Copied link: recognised in {took.ElapsedMilliseconds} ms… popup drawn");
        MediaInfo info;
        try
        {
            var s = Services.S;
            info = MediaCache.Get(url) ?? await Task.Run(() => Services.YtDlp.AnalyzeAsync(url, cts.Token, s.Proxy, s.ForceIpVersion, null));
            MediaCache.Put(url, info);
            FileLog.Info($"Copied link read in {took.ElapsedMilliseconds} ms");
        }
        catch (OperationCanceledException) { return; } // the popup went away
        catch (Exception e) when (e is AnalyzeException or System.ComponentModel.Win32Exception or IOException or System.Text.Json.JsonException)
        {
            FileLog.Info($"Copied link not read ({(e as AnalyzeException)?.Code.ToString() ?? e.GetType().Name})");
            if (cts.IsCancellationRequested || App.Exiting) return;
            vm.Fail(e is AnalyzeException a ? Ui.ErrorText(a.Code, a.Message) : Loc.F("err.engine", e.Message));
            if (ScreenFree && e is AnalyzeException) _vm.Screen.TakeLink(url); // the open screen says why, and offers cookies
            return;
        }
        if (cts.IsCancellationRequested || App.Exiting) return;
        if (info.IsPlaylist)
        {
            vm.Fail(Loc.T("ui.playlist"));
            if (ScreenFree) _vm.Screen.TakeLink(url); // the screen asks for one video
            return;
        }
        if (ScreenFree) _vm.Screen.Show(url, info); // already read: not read again
        vm.Fill(info);
    }

    private void Finished(DownloadJob j)
    {
        if (App.Exiting || _popups.Any(p => p.Vm.Job == j)) return; // an open popup shows the end itself
        var closedWhileRunning = _ours.Remove(j.Id);
        if (!closedWhileRunning && !(j == _vm.Screen.Job && OutOfSight)) return; // the screen shows its own result
        if (j.Status is JobStatus.Completed or JobStatus.Skipped && Services.S.NotifyDone || j.Status == JobStatus.Failed && Services.S.NotifyFailed)
            Show(new PopupViewModel(j));
    }

    private Popup Show(PopupViewModel vm, CancellationTokenSource? reading = null)
    {
        if (_popups.Count == 0 && GetCursorPos(out var at)) _monitor = MonitorFromPoint(at, MONITOR_DEFAULTTOPRIMARY); // the screen the user works on
        if (_popups.Count(p => !p.IsLeaving) >= MaxPopups) _popups.FirstOrDefault(p => !p.IsLeaving && p.Vm.State != PopupState.Working)?.Dismiss();
        var p = new Popup(vm);
        if (reading is not null) p.Leaving += () => { try { reading.Cancel(); } catch (ObjectDisposedException) { } }; // gone: stop reading its link
        vm.OpenRequested += OnOpen;
        // onto the right screen before it is drawn, so it takes that screen's scale
        p.SourceInitialized += (_, _) => { var w = Work(); SetWindowPos(p.Handle, HWND_TOPMOST, w.Left, w.Top, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE); };
        // WPF settles a new window's position after its first frame: place it then, and only then let it fade in
        p.ContentRendered += (_, _) => p.Dispatcher.BeginInvoke(() => { Layout(); p.Reveal(); }, System.Windows.Threading.DispatcherPriority.ContextIdle);
        p.SizeChanged += (_, _) => Layout();
        p.DpiChanged += (_, _) => Layout();
        p.Closed += (_, _) =>
        {
            _popups.Remove(p);
            vm.OpenRequested -= OnOpen;
            if (vm.State == PopupState.Working && vm.Job is { } job && !App.Exiting) _ours.Add(job.Id); // its end gets a popup of its own
            Layout();
        };
        _popups.Add(p);
        p.Show();
        return p;
    }

    private void OnOpen(PopupViewModel vm)
    {
        _win.Bring();
        if (vm.State != PopupState.Found || vm.Info is not { } info) return;
        if (!_vm.Screen.IsBusy) _vm.Screen.Show(vm.Url, info);
        _popups.FirstOrDefault(p => p.Vm == vm)?.Dismiss();
    }

    /// <summary>Stacks the popups in the bottom corner of the screen's work area, above the taskbar.</summary>
    private void Layout()
    {
        if (_popups.Count == 0) return;
        var work = Work();
        var y = work.Bottom; // device pixels
        foreach (var p in _popups.Where(p => p.ActualHeight > 0))
        {
            var s = VisualTreeHelper.GetDpi(p).DpiScaleX;
            int w = (int)Math.Round(p.ActualWidth * s), h = (int)Math.Round(p.ActualHeight * s);
            y -= h;
            SetWindowPos(p.Handle, HWND_TOPMOST, work.Right - w, y, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE);
            y += (int)Math.Round(22 * s); // the windows share their transparent shadow margins: 10 px between cards
        }
    }

    private RECT Work()
    {
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(_monitor, ref info)) // the screen was unplugged
        {
            _monitor = MonitorFromPoint(default, MONITOR_DEFAULTTOPRIMARY);
            GetMonitorInfo(_monitor, ref info);
        }
        return info.rcWork;
    }

    public void Dispose()
    {
        _stop.Cancel();
        Services.Settings.Changed -= OnSettings;
        Services.Queue.JobFinished -= OnFinished;
        if (_listening) RemoveClipboardFormatListener(_source.Handle);
        _listening = false;
        _source.RemoveHook(Hook);
        _tray.Dispose();
        foreach (var p in _popups.ToList()) p.Close();
    }

    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public int dwFlags; }
    private const int MONITOR_DEFAULTTOPRIMARY = 1;
    private const uint SWP_NOSIZE = 0x1, SWP_NOACTIVATE = 0x10;
    private static readonly IntPtr HWND_TOPMOST = new(-1);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool AddClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(POINT p, int flags);
    [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
