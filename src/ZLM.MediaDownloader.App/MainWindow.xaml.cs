using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using ZLM.MediaDownloader.App.ViewModels;
using ZLM.MediaDownloader.App.Views;

namespace ZLM.MediaDownloader.App;

public partial class MainWindow : Window
{
    private bool _inTray;

    public MainWindow()
    {
        InitializeComponent();
        TaskbarItemInfo = new TaskbarItemInfo();
        SourceInitialized += (_, _) =>
        {
            Theme.ApplyTitleBar(this);
            WindowPlace.OnlySides(this, SideDragged);
            WindowPlace.Restore(this, Services.S.WindowPlace);
            KnowScreen();
        };
        StateChanged += (_, _) =>
        {
            if (WindowState == WindowState.Normal) Fit(this, null); // what it shows may have changed meanwhile
            else if (WindowState == WindowState.Minimized && Services.S.MinimizeToTray && !App.Exiting) ToTray();
        };
        LocationChanged += (_, _) => KnowScreen();
        DpiChanged += (_, _) => KnowScreen();
        SizeChanged += (_, _) => { if (Math.Abs(ActualHeight - Host.ActualHeight) > 1) Dispatcher.BeginInvoke(() => Fit(this, null)); }; // Snap made it higher
        DataContextChanged += (_, _) =>
        {
            ShowView();
            Vm.Screen.PropertyChanged += (_, e) => { if (e.PropertyName is nameof(ScreenViewModel.Percent) or nameof(ScreenViewModel.State)) ShowProgress(); };
        };
        PreviewKeyDown += OnKeys;
    }

    /// <summary>The window is as high as what it shows. Near the lower edge of the screen it moves up, so the keys stay in view.</summary>
    private void Fit(object sender, SizeChangedEventArgs? e)
    {
        if (!_settled || Host.Content is null || Host.ActualHeight < 1 || WindowState != WindowState.Normal) return;
        Height = Host.ActualHeight;
        if (IsVisible) WindowPlace.MoveUpInto(this, Height);
    }

    private Rect _screen;

    /// <summary>The screen it is on: never higher than that (the middle part scrolls then), nor so wide that a wide video's picture would not fit whole.</summary>
    private void KnowScreen()
    {
        var work = WindowPlace.WorkArea(this);
        if (work == _screen || WindowState == WindowState.Minimized) return;
        _screen = work;
        Host.MaxHeight = work.Height;
        MaxWidth = Math.Clamp((work.Height - 330) * 16 / 9, MinWidth, 900);
        if (Host.Content is HomeView v) v.Room = work.Height;
    }

    /// <summary>While a side is dragged: the height that belongs to the new width.</summary>
    private double SideDragged(double width)
    {
        Host.Measure(new Size(Math.Clamp(width, MinWidth, MaxWidth), double.PositiveInfinity));
        return Host.DesiredSize.Height;
    }

    private MainViewModel Vm => (MainViewModel)DataContext;

    /// <summary>The screen's view, built when the window is there to show it. Downloads and the screen's state live in the view model, so nothing stops without it.</summary>
    private void ShowView()
    {
        if (_inTray || Host.Content is not null) return;
        _settled = false;
        Host.Content = new HomeView { Room = _screen.Height > 0 ? _screen.Height : double.PositiveInfinity };
        Dispatcher.BeginInvoke(() => { _settled = true; Fit(this, null); }, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    /// <summary>A new view is first measured before its bindings have their values, with every part showing at once: that height is not the window's.</summary>
    private bool _settled;

    private void ShowProgress()
    {
        var s = Vm.Screen;
        TaskbarItemInfo.ProgressState = s.IsWorking ? s.IsProcessing ? TaskbarItemProgressState.Indeterminate : TaskbarItemProgressState.Normal : TaskbarItemProgressState.None;
        TaskbarItemInfo.ProgressValue = s.Percent / 100;
    }

    /// <summary>Next to the clock: off the taskbar, and the pictures are let go. The screen's state and downloads stay.</summary>
    public bool InTray => _inTray;

    public void ToTray()
    {
        KeepPlace();
        _inTray = true;
        Hide();
        Host.Content = null;
        // the dropped view (pictures) is freed now and its pages handed back to Windows, so the app waits
        // next to the clock with little memory; it all comes back when the window does
        Dispatcher.BeginInvoke(() =>
        {
            if (!_inTray) return;
            GC.Collect();
            GC.WaitForPendingFinalizers();
            SetProcessWorkingSetSize(new IntPtr(-1), -1, -1); // -1: this process (a pseudo handle, nothing to close)
        }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
    }

    /// <summary>The window's size and place are kept for the next start (a maximized one is kept as it was before that).</summary>
    public void KeepPlace()
    {
        if (WindowPlace.Of(this) is { } place && place != Services.S.WindowPlace) Services.Settings.Save(Services.S with { WindowPlace = place });
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll")] private static extern bool SetProcessWorkingSetSize(IntPtr process, nint min, nint max);

    public void Bring()
    {
        if (_inTray) { _inTray = false; ShowView(); }
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        AskDetectOnce();
    }

    /// <summary>The settings, at one of their sections.</summary>
    public void OpenSettings(string section) { Vm.Section = section; Vm.ShowSettings = true; Bring(); }

    private int _dimmed;
    /// <summary>+1: a dialog stands over the window; -1: it is gone.</summary>
    public void Dim(int by) => Shade.Visibility = (_dimmed += by) > 0 ? Visibility.Visible : Visibility.Collapsed;

    private bool _asking;

    /// <summary>After an update from a version where detection was off by default: one question, when the window is there. Closing it means no.</summary>
    public void AskDetectOnce()
    {
        if (_asking || !Services.S.AskDetect || !IsVisible) return;
        _asking = true;
        Dispatcher.BeginInvoke(() =>
        {
            var yes = LegalDialogs.AskDetect(this);
            if (App.Exiting) return; // closed with the app, by an update or Windows: no answer, asked again
            Services.Save(s => s with { AskDetect = false });
            Vm.Settings.Detect = yes; // the switch in Settings, which saves it
        }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!App.Exiting)
        {
            e.Cancel = true;
            // next to the clock, X hides like minimize and the app keeps working; Exit in the icon's menu ends it (and cleans up)
            if (Services.S.MinimizeToTray) ToTray();
            else ((App)Application.Current).ExitApp(); // otherwise closing the window closes the app: nothing stays in the background
        }
        base.OnClosing(e);
    }

    // Ctrl+V outside a text box: paste and read the link. Ctrl+L: the link box. Esc: close Settings. Ctrl+,: Settings.
    private void OnKeys(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && Vm.ShowSettings) { Vm.ShowSettings = false; e.Handled = true; return; }
        if (Keyboard.Modifiers != ModifierKeys.Control) return;
        if (e.Key == Key.V && Keyboard.FocusedElement is not TextBox) { Vm.Screen.PasteCommand.Execute(null); e.Handled = true; }
        else if (e.Key == Key.L) { FindUrlBox(Host)?.Focus(); e.Handled = true; }
        else if (e.Key == Key.OemComma) { Vm.ShowSettings = !Vm.ShowSettings; e.Handled = true; }
    }

    private static TextBox? FindUrlBox(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var c = VisualTreeHelper.GetChild(parent, i);
            if (c is TextBox t && AutomationProperties.GetAutomationId(t) == "UrlBox") return t;
            if (FindUrlBox(c) is { } found) return found;
        }
        return null;
    }
}
