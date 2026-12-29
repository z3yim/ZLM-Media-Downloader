using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ZLM.MediaDownloader.App;

/// <summary>What the shared templates (Themes/Styles.xaml) and the glass need to know about an element.</summary>
public static class Look
{
    /// <summary>The corner radius of a button.</summary>
    public static readonly DependencyProperty CornerProperty = DependencyProperty.RegisterAttached("Corner", typeof(CornerRadius), typeof(Look), new PropertyMetadata(new CornerRadius(17)));
    public static CornerRadius GetCorner(DependencyObject o) => (CornerRadius)o.GetValue(CornerProperty);
    public static void SetCorner(DependencyObject o, CornerRadius v) => o.SetValue(CornerProperty, v);

    /// <summary>The drawing at the start of a settings section.</summary>
    public static readonly DependencyProperty IconProperty = DependencyProperty.RegisterAttached("Icon", typeof(Geometry), typeof(Look));
    public static Geometry? GetIcon(DependencyObject o) => (Geometry?)o.GetValue(IconProperty);
    public static void SetIcon(DependencyObject o, Geometry? v) => o.SetValue(IconProperty, v);

    /// <summary>What the element shows ends at round corners of this radius. Set once, in XAML.</summary>
    public static readonly DependencyProperty RoundProperty = DependencyProperty.RegisterAttached("Round", typeof(double), typeof(Look), new PropertyMetadata(0.0, (d, e) =>
    {
        if (d is not FrameworkElement el) return;
        el.SizeChanged += (_, s) =>
        {
            var r = Math.Min((double)e.NewValue, s.NewSize.Height / 2);
            var clip = new RectangleGeometry(new Rect(s.NewSize), r, r);
            clip.Freeze();
            el.Clip = clip;
        };
    }));
    public static double GetRound(DependencyObject o) => (double)o.GetValue(RoundProperty);
    public static void SetRound(DependencyObject o, double v) => o.SetValue(RoundProperty, v);
}

/// <summary>Rows of a settings section, with a hairline between two of them (a note belongs to the row above it).</summary>
public sealed class Rows : StackPanel
{
    public static readonly DependencyProperty LineProperty = DependencyProperty.Register(nameof(Line), typeof(Brush), typeof(Rows), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public Brush? Line { get => (Brush?)GetValue(LineProperty); set => SetValue(LineProperty, value); }

    public Rows() => SetResourceReference(LineProperty, "BorderBrush");

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var thin = 1 / VisualTreeHelper.GetDpi(this).DpiScaleY * Math.Max(1, Math.Floor(VisualTreeHelper.GetDpi(this).DpiScaleY)); // whole pixels
        var first = true;
        foreach (UIElement row in InternalChildren)
        {
            if (row.Visibility != Visibility.Visible || row is TextBlock) continue;
            if (!first) dc.DrawRectangle(Line, null, new Rect(0, VisualTreeHelper.GetOffset(row).Y - ((FrameworkElement)row).Margin.Top, ActualWidth, thin));
            first = false;
        }
    }
}

/// <summary>The keys along the lower edge: those that are shown share the width, the first (the main one) taking the larger part.</summary>
public sealed class KeyRow : Panel
{
    /// <summary>The main key's part, where every other key has 1.</summary>
    public double Main { get; set; } = 1.25;

    /// <summary>With this many keys or more, each gets what its words need, and the rest of the width in equal parts.</summary>
    public int FitFrom { get; set; } = int.MaxValue;

    /// <summary>Between two keys.</summary>
    public double Gap { get; set; } = 8;

    private double[] _needs = [];

    private double Share(Size room, int at, int count) => count >= FitFrom ? Math.Max(0, _needs[at] + (room.Width - _needs.Sum()) / count) : room.Width * (at == 0 ? Main : 1) / (count - 1 + Main);

    protected override Size MeasureOverride(Size room)
    {
        var shown = Shown();
        if (shown.Length >= FitFrom)
            _needs = [.. shown.Select(k => { k.Measure(new Size(double.PositiveInfinity, room.Height)); return k.DesiredSize.Width; })];
        var keys = Without(room, shown.Length);
        foreach (var (key, i) in shown.Select((k, i) => (k, i))) key.Measure(new Size(Share(keys, i, shown.Length), room.Height));
        return new Size(room.Width, shown.Length == 0 ? 0 : shown.Max(k => k.DesiredSize.Height));
    }

    protected override Size ArrangeOverride(Size size)
    {
        var shown = Shown();
        var keys = Without(size, shown.Length);
        var x = 0.0;
        for (var i = 0; i < shown.Length; i++)
        {
            var end = i == shown.Length - 1 ? size.Width : Math.Round(x + Share(keys, i, shown.Length)); // on whole pixels
            shown[i].Arrange(new Rect(x, 0, end - x, size.Height));
            x = end + Gap;
        }
        return size;
    }

    /// <summary>The width that is left for the keys themselves.</summary>
    private Size Without(Size all, int count) => new(Math.Max(0, all.Width - Gap * Math.Max(0, count - 1)), all.Height);

    private UIElement[] Shown() => InternalChildren.Cast<UIElement>().Where(c => c.Visibility == Visibility.Visible).ToArray();
}
