using System.Threading;
using System.Windows;
using System.Windows.Threading;
using ZLM.MediaDownloader.App.ViewModels;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines.Processes;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App;

public partial class App : Application
{
    private Mutex? _single;
    private EventWaitHandle? _wake, _quit, _working;
    private Companion? _companion;
    public static bool Exiting { get; private set; }
    /// <summary>The "Start with Windows" entry of this copy (a test copy with its own data folder has its own).</summary>
    public static WindowsStart StartWithWindows { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args is ["--build-self-test", var report]) // the check of a finished build: nothing below, nothing of the user's
        {
            SetWindowsHookEx(5 /* WH_CBT, this thread only */, NeverActive, IntPtr.Zero, GetCurrentThreadId());
            StartWithWindows = new WindowsStart(AppInfo.Name + ".selftest", ""); // only read
            var code = SelfTest.Run(report);
            Exiting = true;
            Shutdown(code);
            return;
        }
        // a test copy with its own data folder (ZLM_DATA_DIR) runs beside an installed copy, and beside one with another folder
        var tag = Environment.GetEnvironmentVariable("ZLM_DATA_DIR") is { Length: > 0 } own ? "." + Path.GetFileName(Path.TrimEndingDirectorySeparator(own)) : "";
        _single = new Mutex(true, @"Local\ZLM.MediaDownloader.Single" + tag, out var first);
        _wake = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\ZLM.MediaDownloader.Wake" + tag);
        var atSignIn = e.Args.Contains(WindowsStart.Argument); // started by Windows, not by the user: no window comes up by itself
        if (!first) { if (!atSignIn) _wake.Set(); Shutdown(); return; } // bring the running copy to the front instead
        StartWithWindows = new WindowsStart(AppInfo.Name + tag, $"\"{Environment.ProcessPath}\" {WindowsStart.Argument}");
        // for Setup (installer\ZLM_Media_Downloader.iss): it reads "Working" and asks with "Quit", so nobody has to close the app by hand
        _working = new EventWaitHandle(false, EventResetMode.ManualReset, @"Local\ZLM.MediaDownloader.Working" + tag);
        _quit = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\ZLM.MediaDownloader.Quit" + tag);

        DispatcherUnhandledException += OnUnhandled;
        AppDomain.CurrentDomain.UnhandledException += (_, ex) => FileLog.Error("Fatal", ex.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, ex) => { FileLog.Error("Background task", ex.Exception); ex.SetObserved(); };

#if DEBUG
        // test builds only: no window of a test copy can become the active one, so the keyboard stays with the program the user works in
        if (Environment.GetEnvironmentVariable("ZLM_TEST_QUIET") is not null) SetWindowsHookEx(5 /* WH_CBT, this thread only */, NeverActive, IntPtr.Zero, GetCurrentThreadId());
#endif
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((o, _) =>
        {
            var w = (Window)o;
            Theme.ApplyTitleBar(w);
            Theme.Smooth(w);
            w.LocationChanged += (_, _) => Theme.Smooth(w); // moved to a screen that stands upright, or back
        }));
        // ZLM-LEGAL-1 §5: asked before anything is written or downloaded, so "I do not agree" leaves no trace
        var legal = Legal.Load(Legal.Folder);
        var accepted = false;
        if (legal is { ConsentRequired: true } && ConsentDialogEnabled())
        {
            var before = SettingsStore.Read(Path.Combine(ZLM.MediaDownloader.Engines.AppPaths.ResolveRoot(), "settings.json"));
            if (Legal.NeedsConsent(before.LegalAcceptedVersion, legal.TermsVersion))
            {
                if (atSignIn) { Shutdown(); return; } // new terms are asked when the user opens the app
                Loc.SetLanguage(before.Language);
                Theme.Apply(before);
                if (!Views.LegalDialogs.AskConsent(legal, before.Upgraded().ClipboardMonitor)) { Shutdown(); return; }
                accepted = true;
            }
        }

        Services.Init(); // also removes what the last session left behind, after a crash too
        _ = JobObject.Shared; // engines started from now on die with this process, even on a crash
        FileLog.Info($"Start {AppInfo.Name} {AppInfo.Version}");
        if (legal is null) FileLog.Error($"legal.json missing or unreadable in {Legal.Folder}; consent not asked");
        if (accepted) Services.Save(s => s with { LegalAcceptedVersion = legal!.TermsVersion, LegalAcceptedAt = DateTimeOffset.Now });
        Loc.SetLanguage(Services.S.Language);
        Theme.Apply();

        var vm = new MainViewModel();
        var win = new MainWindow { DataContext = vm };
        MainWindow = win;
        // after a silent update Setup starts the app again as it was: next to the clock (--tray) or with its window
        if (atSignIn || e.Args.Contains("--tray") && Services.S.MinimizeToTray) win.ToTray();
        else win.Show();
        win.AskDetectOnce();
        _companion = new Companion(win, vm, keepIcon: atSignIn);

        new Thread(() => { while (_wake.WaitOne()) Dispatcher.BeginInvoke(() => win.Bring()); }) { IsBackground = true }.Start();
        Services.Queue.ActiveCountChanged += () => { if (Services.Queue.HasWork) _working!.Set(); else _working!.Reset(); };
        // never during a download or a conversion: Setup sees "Working" and waits
        new Thread(() => { while (_quit!.WaitOne()) Dispatcher.BeginInvoke(() => { if (!Services.Queue.HasWork) ExitApp(ask: false); }); }) { IsBackground = true }.Start();
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () => vm.Engines.AutoAsync(later: atSignIn));
    }

    /// <summary>No window of this process becomes the active one: the keyboard stays with the program the user works in (tests only).</summary>
    private delegate IntPtr Cbt(int code, IntPtr w, IntPtr l);
    private static readonly Cbt NeverActive = (code, w, l) => code is 5 or 9 /* HCBT_ACTIVATE, HCBT_SETFOCUS */ ? 1 : CallNextHookEx(IntPtr.Zero, code, w, l);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern IntPtr SetWindowsHookEx(int kind, Cbt call, IntPtr module, uint thread);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr w, IntPtr l);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();

    private string? _told;

    /// <summary>One action went wrong: it is logged and said once, and the app goes on. Before there is a window there is nothing to go on with.</summary>
    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs ex)
    {
        ex.Handled = true;
        FileLog.Error("Unhandled UI exception", ex.Exception);
        var text = Loc.F("err.crash", ex.Exception.Message);
        var started = _companion is not null;
        if (text != _told) // the same one again (a timer, a redraw) must not bury the user in messages
        {
            _told = text;
            try { Ui.Error(text); }
            catch (Exception e) when (e is InvalidOperationException or System.Windows.Markup.XamlParseException) { FileLog.Error("Error message", e); }
        }
        if (!started && !Exiting) Shutdown(1);
    }

    /// <summary>
    /// A test copy (ZLM_DATA_DIR, as tools/ui/start.ps1 runs it) skips the consent dialog so automated runs are not
    /// blocked; ZLM_LEGAL_CONSENT=1 turns it back on there. A normal start always asks.
    /// </summary>
    private static bool ConsentDialogEnabled() =>
        string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ZLM_DATA_DIR")) || Environment.GetEnvironmentVariable("ZLM_LEGAL_CONSENT") == "1";

    /// <summary>
    /// Closing ends everything: running downloads are cancelled (after asking), the engines stop with the process, and
    /// the session's leftovers are removed: partial and cancelled files, merge parts, thumbnails, cache and logs.
    /// </summary>
    public void ExitApp(bool ask = true)
    {
        if (Exiting) return;
        if (ask && Services.Queue.ActiveCount > 0 && !Ui.Confirm(Loc.T("ui.confirmexit"), bad: true)) return;
        Exiting = true;
        (MainWindow as MainWindow)?.KeepPlace();
        MainWindow?.Hide();
        _companion?.Dispose(); // the clipboard listener stops, the icon leaves the notification area, the popups close
        Services.Queue.CancelAll();
        // give the engines up to 5 s to let go of their files, while the queue's own messages keep flowing
        var until = DateTime.UtcNow.AddSeconds(5);
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(TimeSpan.FromMilliseconds(50), DispatcherPriority.Background,
            (_, _) => { if (Services.Queue.ActiveCount == 0 || DateTime.UtcNow > until) frame.Continue = false; }, Dispatcher);
        Dispatcher.PushFrame(frame);
        timer.Stop();
        FileLog.Info("Exit");
        try { Services.Cache.CleanAll(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // whatever is left goes at the next start
        Shutdown();
    }
}
