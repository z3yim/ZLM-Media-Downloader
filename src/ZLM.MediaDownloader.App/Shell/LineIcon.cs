using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// &lt;local:LineIcon Width="20" Height="20" Data="{StaticResource Ico.video}"/&gt;: a line drawing on the 24 grid (Themes/Brand.xaml) in the
/// colour of the text around it, never mirrored. Its points are moved to the screen's own pixels at the size and scale it is shown
/// at, so a straight line fills whole pixels instead of two half-grey ones. The line is as thick at 16 as at 20, so icons of two sizes
/// next to each other look like one set.
/// </summary>
public class LineIcon : FrameworkElement
{
    private const double Grid = 24;
    private const double Line = 1.5;
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(nameof(Data), typeof(Geometry), typeof(LineIcon),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(LineIcon),
        new FrameworkPropertyMetadata(SystemColors.ControlTextBrush, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    public Geometry? Data { get => (Geometry?)GetValue(DataProperty); set => SetValue(DataProperty, value); }
    public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

    public LineIcon() => FlowDirection = FlowDirection.LeftToRight;

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi) { base.OnDpiChanged(oldDpi, newDpi); InvalidateVisual(); }

    protected override void OnRender(DrawingContext dc)
    {
        var size = Math.Min(ActualWidth, ActualHeight);
        if (Data is not { } data || size <= 0) return;
        var dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var pen = new Pen(Foreground, Thickness(size)) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        dc.DrawGeometry(null, pen, Fit(data, size, dpi));
    }

    /// <summary>Only a large sign (the site in the place of a picture) has a heavier line.</summary>
    private static double Thickness(double size) => Line * Math.Max(1, size / Grid);

    /// <summary>The drawing at this size, its points on whole pixels (a line an even number of pixels wide) or in their middle (an odd one).</summary>
    private Geometry Fit(Geometry data, double size, double dpi)
    {
        var scale = size / Grid;
        var middle = Math.Max(1, Math.Round(Thickness(size) * dpi - 0.01)) % 2 / 2;
        // halfway between two pixels: towards the centre on both sides, so a drawing stays symmetrical
        double At(double v) => (Math.Round(v * scale * dpi - middle - Math.Sign(v - Grid / 2) * 0.01) + middle) / dpi;
        Point On(Point p) => new(At(p.X), At(p.Y));
        var g = PathGeometry.CreateFromGeometry(data).CloneCurrentValue();
        foreach (var f in g.Figures)
        {
            f.StartPoint = On(f.StartPoint);
            foreach (var s in f.Segments)
                switch (s)
                {
                    case LineSegment l: l.Point = On(l.Point); break;
                    case PolyLineSegment l: l.Points = [.. l.Points.Select(On)]; break;
                    case ArcSegment a: a.Point = On(a.Point); a.Size = new Size(a.Size.Width * scale, a.Size.Height * scale); break;
                    default: throw new NotSupportedException($"{s.GetType().Name} in an icon."); // the icons are lines and arcs
                }
        }
        g.Freeze();
        return g;
    }
}
