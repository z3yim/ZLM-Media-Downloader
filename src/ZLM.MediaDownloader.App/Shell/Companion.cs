using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using ZLM.MediaDownloader.App.ViewModels;
using ZLM.MediaDownloader.App.Views;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines.YtDlp;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// What works while the window is out of sight: copied links (<see cref="ClipboardWatch"/>), the icon in
/// the notification area and the app's own desktop popups. A copied link is read in the background and offered in a
/// popup above the taskbar, whether the window is open, minimized or hidden (also while Windows' Do not disturb is on:
/// the popup is the app's own window, not a Windows notification); when the window is open and free, the screen shows
/// it too. Nothing copied is stored: only the last link is held in memory, to skip copies of the same link.
/// </summary>
public sealed class Companion : IDisposable
{
    private const int WM_SETTINGCHANGE = 0x001A;
    private const int MaxPopups = 4;
    private readonly MainWindow _win;
    private readonly MainViewModel _vm;
    private readonly HwndSource _source;
    private readonly Tray _tray;
    private readonly List<Popup> _popups = [];       // oldest first, stacked from the taskbar up
    private readonly HashSet<long> _ours = [];       // downloads whose popup was closed while they ran
    private readonly ClipboardWatch _clipboard;
    private readonly bool _keepIcon;
    private string? _last;
    private DateTime _lastAt;
    /// <summary>Some apps report one copy two or three times; a link copied again after this is a new request.</summary>
    private static readonly TimeSpan SameCopy = TimeSpan.FromSeconds(2);
    private IntPtr _monitor;

    /// <param name="keepIcon">Started by Windows without a window: the icon is the way to it, whatever "Minimize next to the clock" says.</param>
    public Companion(MainWindow win, MainViewModel vm, bool keepIcon)
    {
        _keepIcon = keepIcon;
        _clipboard = new ClipboardWatch(Copied);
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
        _clipboard.On = s.ClipboardMonitor;
        if (!s.ClipboardMonitor) _last = null;
        _tray.Visible = s.MinimizeToTray || _keepIcon;
        if (!_tray.Visible && !_win.IsVisible) _win.Bring(); // never leave the window hidden without its icon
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
        if (msg == WM_SETTINGCHANGE && l != IntPtr.Zero && Marshal.PtrToStringUni(l) == "ImmersiveColorSet") _win.Dispatcher.BeginInvoke(Theme.Follow); // also while it waits next to the clock
#if DEBUG
        // test builds only: a popup for the link in <data>\test-link.txt (WM_APP + 1), so a test does not touch the clipboard
        if (msg == 0x8001) _win.Dispatcher.BeginInvoke(() => Find(System.IO.File.ReadAllText(System.IO.Path.Combine(Environment.GetEnvironmentVariable("ZLM_DATA_DIR")!, "test-link.txt")).Trim(), System.Diagnostics.Stopwatch.StartNew()));
        // and the same text as if it had been copied (WM_APP + 2)
        if (msg == 0x8002 && _clipboard.On && UrlText.Copied(System.IO.File.ReadAllText(System.IO.Path.Combine(Environment.GetEnvironmentVariable("ZLM_DATA_DIR")!, "test-link.txt"))) is { } copied) _win.Dispatcher.BeginInvoke(() => Copied(copied, false));
        // a click or a text from a test, done in here: UI Automation from outside brings the window to the front, and takes what the user types (WM_APP + 3)
        if (msg == 0x8003) { handled = true; return DoForTest(System.IO.File.ReadAllText(System.IO.Path.Combine(Environment.GetEnvironmentVariable("ZLM_DATA_DIR")!, "test-do.txt")).Split('|')) ? 1 : 2; }
        // the window as if it had moved to a screen with another scale, wParam = dots per inch (WM_APP + 4)
        if (msg == 0x8004)
        {
            var at = new RECT(); GetWindowRect(hwnd, ref at);
            var by = w.ToInt32() / 96.0 / VisualTreeHelper.GetDpi(_win).DpiScaleX;
            at.Right = at.Left + (int)Math.Round((at.Right - at.Left) * by); at.Bottom = at.Top + (int)Math.Round((at.Bottom - at.Top) * by);
            SendMessage(hwnd, 0x02E0 /* WM_DPICHANGED */, w.ToInt32() << 16 | w.ToInt32(), ref at);
        }
#endif
        return IntPtr.Zero;
    }

#if DEBUG
    private bool DoForTest(string[] what)
    {
        static FrameworkElement? In(DependencyObject at, string id)
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(at); i++)
            {
                var c = VisualTreeHelper.GetChild(at, i);
                if (c is FrameworkElement { IsVisible: true } e && System.Windows.Automation.AutomationProperties.GetAutomationId(e) == id) return e;
                if (In(c, id) is { } found) return found;
            }
            return null;
        }
        var el = Application.Current.Windows.OfType<Window>().Select(w => In(w, what[1])).FirstOrDefault(e => e is not null);
        if (el is null) return false;
        if (el is TextBox box && what[0] == "text") { FocusManager.SetFocusedElement(_win, box); box.Text = what[2]; }
        else if (el is Expander part) part.IsExpanded = true;
        else if (el is ComboBox list) list.IsDropDownOpen = what[0] == "open";
        else if (el is System.Windows.Controls.Primitives.ToggleButton { Command: null } t) t.IsChecked = el is RadioButton || t.IsChecked != true;
        else if (el is Button b) ((System.Windows.Automation.Provider.IInvokeProvider)new System.Windows.Automation.Peers.ButtonAutomationPeer(b)).Invoke();
        return true;
    }
#endif

    private void Copied(string url, bool missed)
    {
        if (App.Exiting) return;
        var took = System.Diagnostics.Stopwatch.StartNew();
        var now = DateTime.UtcNow;
        if (url == _last && (missed || now - _lastAt < SameCopy)) return; // the same copy, reported again
        _last = url;
        _lastAt = now;
        if (!OutOfSight && _vm.ShowSettings && !_vm.ShowSetup && !ComponentDispatcher.IsThreadModal && BackToScreen(url)) return;
        if (_popups.FirstOrDefault(p => p.Vm.Url == url && !p.IsLeaving) is { } open)
        {
            open.Vm.RetryCommand.Execute(null); // already offered; one that failed tries again
            return;
        }
        if (Services.S.NotifyFound) Find(url, took);
        else if (!_vm.Screen.IsBusy && url != _vm.Screen.ShownLink) _vm.Screen.TakeLink(url); // no popups: it waits on the screen
    }

    /// <summary>
    /// A link was copied while Settings are open: back to the screen, which reads it there, without a popup and without taking the
    /// keyboard from another app. A download the screen shows goes on, and its end gets a popup. False: that link is being
    /// downloaded out of sight, and is shown the usual way.
    /// </summary>
    private bool BackToScreen(string url)
    {
        // a text field saves when it is left: what was just typed counts too
        if (FocusManager.GetFocusedElement(_win) is TextBox field) field.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        _vm.ShowSettings = false;
        var screen = _vm.Screen;
        if (url == screen.ShownLink || screen.IsAnalyzing && url == UrlText.Extract(screen.Url).FirstOrDefault()) return true; // it is there already
        if (Services.Queue.Jobs.Any(j => !j.IsFinished && j.Url == url)) return false;
        _popups.FirstOrDefault(p => p.Vm.Url == url && !p.IsLeaving)?.Dismiss(); // the screen offers it now
        if (screen.IsBusy && screen.Job is { } running) _ours.Add(running.Id);
        screen.TakeLink(url);
        return true;
    }

    /// <summary>
    /// Shows the popup at once and reads the link behind it; the popup fills in when the link is read. Closing the popup
    /// stops the reading. A link read in the last minutes is not read again, and one that is being downloaded shows that download.
    /// </summary>
    private void Find(string url, System.Diagnostics.Stopwatch took)
    {
        var running = Services.Queue.Jobs.FirstOrDefault(j => !j.IsFinished && j.Url == url);
        var vm = running is null ? new PopupViewModel(url) : new PopupViewModel(running);
        var popup = Show(vm);
        popup.ContentRendered += (_, _) => FileLog.Info($"Copied link: popup drawn in {took.ElapsedMilliseconds} ms");
        if (running is not null) return;
        vm.LinkRead += v =>
        {
            if (!ScreenFree) return;
            // the open window says the same: what was read, or why not
            if (v.Failure is { } why) _vm.Screen.ShowFailure(url, why);
            else if (v.Info is { } info) _vm.Screen.Show(url, info);
        };
        _ = vm.ReadAsync();
    }

    private void Finished(DownloadJob j)
    {
        if (App.Exiting || _popups.Any(p => p.Vm.Job == j)) return; // an open popup shows the end itself
        var closedWhileRunning = _ours.Remove(j.Id);
        if (!closedWhileRunning && !(j == _vm.Screen.Job && OutOfSight)) return; // the screen shows its own result
        if (j.Status is JobStatus.Completed or JobStatus.Skipped && Services.S.NotifyDone || j.Status == JobStatus.Failed && Services.S.NotifyFailed)
            Show(new PopupViewModel(j));
    }

    private Popup Show(PopupViewModel vm)
    {
        if (_popups.Count == 0 && GetCursorPos(out var at)) _monitor = MonitorFromPoint(at, MONITOR_DEFAULTTOPRIMARY); // the screen the user works on
#if DEBUG
        // test builds only: the popups stay on the screen the test window was opened on
        if (Application.Current.MainWindow is { } test) _monitor = MonitorFromWindow(new WindowInteropHelper(test).Handle, MONITOR_DEFAULTTOPRIMARY);
#endif
        // room for the new one; a running or failed download stays until the user closes it
        if (_popups.Count(p => !p.IsLeaving) >= MaxPopups) _popups.FirstOrDefault(p => !p.IsLeaving && p.Vm.State is not (PopupState.Working or PopupState.Failed))?.Dismiss();
        var p = new Popup(vm);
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
        int y = work.Bottom, right = work.Right; // device pixels
        foreach (var p in _popups.Where(p => p.ActualHeight > 0))
        {
            var s = VisualTreeHelper.GetDpi(p).DpiScaleX;
            int w = (int)Math.Round(p.ActualWidth * s), h = (int)Math.Round(p.ActualHeight * s);
            if (y - h < work.Top && y != work.Bottom) { y = work.Bottom; right -= w - (int)Math.Round(22 * s); } // the column is full: another beside it
            y -= h;
            SetWindowPos(p.Handle, HWND_TOPMOST, Math.Max(work.Left, right - w), Math.Max(work.Top, y), 0, 0, SWP_NOSIZE | SWP_NOACTIVATE);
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
        Services.Settings.Changed -= OnSettings;
        Services.Queue.JobFinished -= OnFinished;
        _clipboard.Dispose();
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
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(POINT p, int flags);
#if DEBUG
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr h, int flags);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr h, ref RECT at);
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, ref RECT at);
#endif
    [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
