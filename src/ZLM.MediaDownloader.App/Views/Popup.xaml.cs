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
        // the whole picture: a wide one 84 high, a square one 96, an upright one 124, each as wide as its own shape makes it
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(MediaPicture.RatioProperty, typeof(MediaPicture)).AddValueChanged(Pic, Shape);
        Shape(this, EventArgs.Empty);
        _hide.Tick += (_, _) => Dismiss();
        vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(PopupViewModel.State)) Arm(); };
        vm.CloseRequested += Dismiss;
        MouseEnter += (_, _) => _hide.Stop();
        MouseLeave += (_, _) => Arm();
        Closed += (_, _) => { System.ComponentModel.DependencyPropertyDescriptor.FromProperty(MediaPicture.RatioProperty, typeof(MediaPicture)).RemoveValueChanged(Pic, Shape); _hide.Stop(); _leaving = true; vm.Detach(); };
    }

    public PopupViewModel Vm { get; }

    private void Shape(object? sender, EventArgs e)
    {
        Pic.Height = Pic.IsWide ? 84 : Pic.Ratio > 0.8 ? 96 : 124;
        Pic.Width = Math.Round(Math.Min(Pic.Height * Pic.Ratio, 160));
        if (Pic.Ratio > 160 / 84.0) Pic.Height = Math.Round(Pic.Width / Pic.Ratio); // a very wide picture: smaller, still whole
    }

    /// <summary>The progress grows out of the key that was pressed.</summary>
    private void Pressed(object sender, RoutedEventArgs e) => Run.SetValue(Motion.FromEndProperty, sender == AudioKey);

    /// <summary>The picture ends at the card's round corners.</summary>
    private void KeepRounded(object sender, SizeChangedEventArgs e) => Card.Clip = new System.Windows.Media.RectangleGeometry(new Rect(e.NewSize), Card.CornerRadius.TopLeft, Card.CornerRadius.TopLeft);

    /// <summary>On its way out (fading) or closed.</summary>
    public bool IsLeaving => _leaving;
    public IntPtr Handle => new WindowInteropHelper(this).Handle;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        SetWindowLongPtr(Handle, GWL_EXSTYLE, GetWindowLongPtr(Handle, GWL_EXSTYLE) | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW);
    }

    /// <summary>The 15 seconds start again; they do not run while the link is read, a download runs, or the mouse is over the popup. A failure stays until the user acts.</summary>
    private void Arm()
    {
        _hide.Stop();
        if (!_leaving && Vm.State is PopupState.Found or PopupState.Done && !IsMouseOver) _hide.Start();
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
        _hide.Stop();
        Vm.Detach(); // gone: its link is not read any further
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
