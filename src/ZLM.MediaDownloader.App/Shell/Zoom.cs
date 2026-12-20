using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// l:Zoom.Base="W,H" on a ScrollViewer: its content grows with the window as one piece (text, icons, logos,
/// picture and spacing together) once the window is larger than W×H, and returns to its own size below that.
/// Sizes are in device-independent pixels, so any resolution and DPI give the same proportions. Text, icons and
/// logos are vectors and stay sharp at any scale. The content is at least as tall as the view, so its star rows
/// share out the free space; it scrolls only when its fixed parts alone are taller.
/// </summary>
public static class Zoom
{
    private const double Largest = 3;

    public static readonly DependencyProperty BaseProperty =
        DependencyProperty.RegisterAttached("Base", typeof(Size), typeof(Zoom), new PropertyMetadata(Size.Empty, OnBase));
    public static Size GetBase(DependencyObject o) => (Size)o.GetValue(BaseProperty);
    public static void SetBase(DependencyObject o, Size v) => o.SetValue(BaseProperty, v);

    private static void OnBase(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ScrollViewer sv) return;
        sv.SizeChanged -= Fit;
        sv.SizeChanged += Fit;
    }

    /// <summary>Scale for a viewport of <paramref name="width"/>×<paramref name="height"/>: 1 up to the base size, at most 3.</summary>
    public static double ScaleFor(Size b, double width, double height) =>
        b.IsEmpty || b.Width <= 0 || b.Height <= 0 ? 1 : Math.Round(Math.Clamp(Math.Min(width / b.Width, height / b.Height), 1, Largest), 3);

    private static void Fit(object sender, SizeChangedEventArgs e)
    {
        var sv = (ScrollViewer)sender;
        if (sv.Content is not FrameworkElement content) return;
        var s = ScaleFor(GetBase(sv), sv.ActualWidth, sv.ActualHeight);
        if (content.LayoutTransform is ScaleTransform t) { t.ScaleX = s; t.ScaleY = s; }
        else content.LayoutTransform = new ScaleTransform(s, s);
        content.MinHeight = Math.Max(0, Math.Floor(sv.ActualHeight / s) - content.Margin.Top - content.Margin.Bottom);
    }
}
