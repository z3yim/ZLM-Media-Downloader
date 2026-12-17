using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using ZLM.MediaDownloader.App.ViewModels;
using ZLM.MediaDownloader.App.Views.Designs;

namespace ZLM.MediaDownloader.App;

public partial class MainWindow : Window
{
    private string? _design;
    private WindowState _restore = WindowState.Normal;
    private bool _inTray;

    public MainWindow()
    {
        InitializeComponent();
        TaskbarItemInfo = new TaskbarItemInfo();
        SourceInitialized += (_, _) =>
        {
            // let the window's backdrop (Mica) show where a design leaves the background open
            if (HwndSource.FromHwnd(new WindowInteropHelper(this).Handle) is { CompositionTarget: { } t }) t.BackgroundColor = Colors.Transparent;
            Theme.ApplyTitleBar(this);
        };
        Theme.Changed += ShowDesign;
        StateChanged += (_, _) =>
        {
            Root.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0); // a maximised window spills past the screen edge
            if (WindowState != WindowState.Minimized) _restore = WindowState;
            else if (Services.S.MinimizeToTray && !App.Exiting) ToTray();
        };
        DataContextChanged += (_, _) =>
        {
            ShowDesign();
            Vm.Screen.PropertyChanged += (_, e) => { if (e.PropertyName is nameof(ScreenViewModel.Percent) or nameof(ScreenViewModel.State)) ShowProgress(); };
        };
        PreviewKeyDown += OnKeys;
    }

    private MainViewModel Vm => (MainViewModel)DataContext;

    /// <summary>Builds the active design's view, and only that one. Downloads and the screen's state live in the view model, so nothing stops.</summary>
    private void ShowDesign()
    {
        if (_inTray) { _design = null; return; } // built when the window comes back
        if (_design == Theme.Design && Host.Content is not null) return;
        _design = Theme.Design;
        Host.Content = Designs.Create(_design);
    }

    private void ShowProgress()
    {
        var s = Vm.Screen;
        TaskbarItemInfo.ProgressState = s.IsWorking ? s.IsProcessing ? TaskbarItemProgressState.Indeterminate : TaskbarItemProgressState.Normal : TaskbarItemProgressState.None;
        TaskbarItemInfo.ProgressValue = s.Percent / 100;
    }

    /// <summary>Next to the clock: off the taskbar, and the design's pictures and effects are let go. The screen's state and downloads stay.</summary>
    public bool InTray => _inTray;

    public void ToTray()
    {
        _inTray = true;
        Hide();
        Host.Content = null;
        _design = null;
        // the dropped design (pictures, effects) is freed now and its pages handed back to Windows, so the app waits
        // next to the clock with little memory; it all comes back when the window does
        Dispatcher.BeginInvoke(() =>
        {
            if (!_inTray) return;
            GC.Collect();
            GC.WaitForPendingFinalizers();
            SetProcessWorkingSetSize(new IntPtr(-1), -1, -1); // -1: this process (a pseudo handle, nothing to close)
        }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll")] private static extern bool SetProcessWorkingSetSize(IntPtr process, nint min, nint max);

    public void Bring()
    {
        if (_inTray) { _inTray = false; ShowDesign(); }
        Show();
        if (WindowState == WindowState.Minimized) WindowState = _restore;
        Activate();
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
