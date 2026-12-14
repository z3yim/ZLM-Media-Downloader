using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace ZLM.MediaDownloader.App.Views;

/// <summary>
/// The window keeps Windows' real caption buttons (so clicks, Snap layouts and accessibility are Windows' own), but
/// a design that paints the whole window hides them. This bar then draws them at the exact place Windows reports,
/// with the hover state taken from the non-client mouse messages. The Mica design shows the real ones through.
/// </summary>
public partial class TitleBar
{
    private const int WM_NCMOUSEMOVE = 0x00A0, WM_NCMOUSELEAVE = 0x02A2, HTMINBUTTON = 8, HTMAXBUTTON = 9, HTCLOSE = 20;
    private Window? _window;
    private int _hover;
    private readonly DispatcherTimer _leave = new() { Interval = TimeSpan.FromMilliseconds(120) };

    public TitleBar()
    {
        InitializeComponent();
        Loaded += (_, _) => Attach();
        _leave.Tick += (_, _) => { if (!OverCaption()) Hover(0); };
        Theme.Changed += Paint;
    }

    private void Attach()
    {
        if (_window is not null || Window.GetWindow(this) is not { } w) return;
        _window = w;
        if (PresentationSource.FromVisual(w) is HwndSource src) src.AddHook(Hook);
        w.StateChanged += (_, _) => { MaxGlyph.Text = w.WindowState == WindowState.Maximized ? "" : ""; Place(); };
        w.SizeChanged += (_, _) => Place();
        w.DpiChanged += (_, _) => Place();
        Place();
        Paint();
    }

    /// <summary>Size and place the drawn buttons on Windows' own (DWMWA_CAPTION_BUTTON_BOUNDS).</summary>
    private void Place()
    {
        if (_window is null) return;
        var h = new WindowInteropHelper(_window).Handle;
        if (DwmGetWindowAttribute(h, 5, out var r, Marshal.SizeOf<Rect>()) != 0 || r.Right <= r.Left) return;
        var dpi = VisualTreeHelper.GetDpi(this);
        var width = (r.Right - r.Left) / dpi.DpiScaleX;
        Caption.Height = (r.Bottom - r.Top) / dpi.DpiScaleY;
        foreach (var b in new[] { MinBtn, MaxBtn, CloseBtn }) b.Width = width / 3;
        // a maximised window's root is inset (MainWindow); the bounds are measured from the window's own edge
        var inset = _window.WindowState == WindowState.Maximized ? 7 : 0;
        Caption.Margin = new Thickness(0, Math.Max(0, r.Top / dpi.DpiScaleY - inset), 0, 0);
        Bar.Margin = new Thickness(16, 0, width + 8, 0);
    }

    /// <summary>The Mica design leaves the title area open, so Windows' own buttons show; the others paint over it.</summary>
    private void Paint() => Caption.Visibility = Theme.Design == "mica" && Theme.MicaSupported ? Visibility.Collapsed : Visibility.Visible;

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        if (msg == WM_NCMOUSEMOVE) { Hover((int)w); _leave.Start(); }
        else if (msg == WM_NCMOUSELEAVE) Hover(0);
        return IntPtr.Zero;
    }

    private void Hover(int hit)
    {
        if (hit is not (HTMINBUTTON or HTMAXBUTTON or HTCLOSE)) hit = 0;
        if (hit == 0) _leave.Stop();
        if (hit == _hover) return;
        _hover = hit;
        foreach (var (b, code) in new[] { (MinBtn, HTMINBUTTON), (MaxBtn, HTMAXBUTTON), (CloseBtn, HTCLOSE) })
        {
            if (code != hit) { b.ClearValue(Border.BackgroundProperty); b.ClearValue(TextElement.ForegroundProperty); }
            else if (code == HTCLOSE) { b.Background = new SolidColorBrush(Color.FromRgb(0xC4, 0x2B, 0x1C)); TextElement.SetForeground(b, Brushes.White); }
            else b.SetResourceReference(Border.BackgroundProperty, "Surface2");
        }
    }

    private bool OverCaption()
    {
        if (_window is null || !GetCursorPos(out var p)) return false;
        var pt = Caption.PointFromScreen(new Point(p.X, p.Y));
        return pt.X >= 0 && pt.Y >= 0 && pt.X <= Caption.ActualWidth && pt.Y <= Caption.ActualHeight;
    }

    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct Pt { public int X, Y; }
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out Rect value, int size);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Pt p);
}
