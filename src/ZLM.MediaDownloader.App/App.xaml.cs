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
    private EventWaitHandle? _wake;
    private Companion? _companion;
    public static bool Exiting { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // a test copy with its own data folder (ZLM_DATA_DIR) runs beside an installed copy
        var tag = string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ZLM_DATA_DIR")) ? "" : ".dev";
        _single = new Mutex(true, @"Local\ZLM.MediaDownloader.Single" + tag, out var first);
        _wake = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\ZLM.MediaDownloader.Wake" + tag);
        if (!first) { _wake.Set(); Shutdown(); return; } // bring the running copy to the front instead

        DispatcherUnhandledException += (_, ex) => { FileLog.Error("Unhandled UI exception", ex.Exception); Ui.Error(Loc.F("err.crash", ex.Exception.Message)); ex.Handled = true; };
        AppDomain.CurrentDomain.UnhandledException += (_, ex) => FileLog.Error("Fatal", ex.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, ex) => { FileLog.Error("Background task", ex.Exception); ex.SetObserved(); };

        Services.Init(); // also removes what the last session left behind, after a crash too
        _ = JobObject.Shared; // engines started from now on die with this process, even on a crash
        FileLog.Info($"Start {AppInfo.Name} {AppInfo.Version}");
        Loc.SetLanguage(Services.S.Language);
        Theme.Apply();
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((w, _) => Theme.ApplyTitleBar((Window)w)));

        var vm = new MainViewModel();
        var win = new MainWindow { DataContext = vm };
        MainWindow = win;
        win.Show();
        _companion = new Companion(win, vm);

        new Thread(() => { while (_wake.WaitOne()) Dispatcher.BeginInvoke(() => win.Bring()); }) { IsBackground = true }.Start();
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () => vm.Engines.AutoAsync());
    }

    /// <summary>
    /// Closing ends everything: running downloads are cancelled (after asking), the engines stop with the process, and
    /// the session's leftovers are removed: partial and cancelled files, merge parts, thumbnails, cache and logs.
    /// </summary>
    public void ExitApp(bool ask = true)
    {
        if (Exiting) return;
        if (ask && Services.Queue.ActiveCount > 0 && !Ui.Confirm(Loc.T("ui.confirmexit"))) return;
        Exiting = true;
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
