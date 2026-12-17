using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using ZLM.MediaDownloader.App.ViewModels;

namespace ZLM.MediaDownloader.App.Views;

/// <summary>
/// A small window above the taskbar that never takes the focus (WS_EX_NOACTIVATE): what the user is typing stays
/// where it is. It leaves on its own after 15 seconds unless the mouse is over it or a download is running.
/// </summary>
public partial class Popup : Window
{
    private static readonly TimeSpan Linger = TimeSpan.FromSeconds(15);
    private readonly DispatcherTimer _hide = new() { Interval = Linger };
    private bool _leaving;

    public Popup(PopupViewModel vm)
    {
        Vm = vm;
        DataContext = vm;
        InitializeComponent();
        _hide.Tick += (_, _) => Dismiss();
        vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(PopupViewModel.State)) Arm(); };
        vm.CloseRequested += Dismiss;
        MouseEnter += (_, _) => _hide.Stop();
        MouseLeave += (_, _) => Arm();
        Closed += (_, _) => { _hide.Stop(); vm.Detach(); if (!_leaving) { _leaving = true; Leaving?.Invoke(); } };
    }

    public PopupViewModel Vm { get; }

    /// <summary>On its way out (fading) or closed.</summary>
    public bool IsLeaving => _leaving;
    /// <summary>Raised once, when the popup starts to leave or is closed.</summary>
    public event Action? Leaving;
    public IntPtr Handle => new WindowInteropHelper(this).Handle;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        SetWindowLongPtr(Handle, GWL_EXSTYLE, GetWindowLongPtr(Handle, GWL_EXSTYLE) | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW);
    }

    /// <summary>The 15 seconds start again; they do not run while the link is read, a download runs or failed, or the mouse is over the popup.</summary>
    private void Arm()
    {
        _hide.Stop();
        // a failed download stays until the user retries or closes it; a link that could not be read still leaves
        if (!_leaving && Vm.State is not (PopupState.Working or PopupState.Reading) && !(Vm.State == PopupState.Failed && Vm.Job is not null) && !IsMouseOver) _hide.Start();
    }

    public void Reveal()
    {
        Arm();
        if (!SystemParameters.ClientAreaAnimation) { Opacity = 1; return; }
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease });
        Rise.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease });
    }

    public void Dismiss()
    {
        if (_leaving) return;
        _leaving = true;
        Leaving?.Invoke();
        _hide.Stop();
        if (!SystemParameters.ClientAreaAnimation || !IsLoaded) { Close(); return; }
        var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(170));
        fade.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, fade);
        Rise.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, new DoubleAnimation(8, TimeSpan.FromMilliseconds(170)));
    }

    private const int GWL_EXSTYLE = -20;
    private const long WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOOLWINDOW = 0x80;
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern long GetWindowLongPtr(IntPtr h, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern long SetWindowLongPtr(IntPtr h, int index, long value);
}
