using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ZLM.MediaDownloader.App;

/// <summary>What the shared templates (Themes/Styles.xaml) and the glass need to know about an element.</summary>
public static class Look
{
    /// <summary>The corner radius of a button.</summary>
    public static readonly DependencyProperty CornerProperty = DependencyProperty.RegisterAttached("Corner", typeof(CornerRadius), typeof(Look), new PropertyMetadata(new CornerRadius(10)));
    public static CornerRadius GetCorner(DependencyObject o) => (CornerRadius)o.GetValue(CornerProperty);
    public static void SetCorner(DependencyObject o, CornerRadius v) => o.SetValue(CornerProperty, v);

    /// <summary>The drawing at the start of a button or a key.</summary>
    public static readonly DependencyProperty IconProperty = DependencyProperty.RegisterAttached("Icon", typeof(Geometry), typeof(Look));
    public static Geometry? GetIcon(DependencyObject o) => (Geometry?)o.GetValue(IconProperty);
    public static void SetIcon(DependencyObject o, Geometry? v) => o.SetValue(IconProperty, v);

    /// <summary>What a key gives, under its name: 2160p, MP3, 1280×720.</summary>
    public static readonly DependencyProperty TagProperty = DependencyProperty.RegisterAttached("Tag", typeof(string), typeof(Look));
    public static string? GetTag(DependencyObject o) => (string?)o.GetValue(TagProperty);
    public static void SetTag(DependencyObject o, string? v) => o.SetValue(TagProperty, v);

    /// <summary>A key whose tag stands beside its name, and the lit one.</summary>
    public static readonly DependencyProperty LowProperty = DependencyProperty.RegisterAttached("Low", typeof(bool), typeof(Look));
    public static bool GetLow(DependencyObject o) => (bool)o.GetValue(LowProperty);
    public static void SetLow(DependencyObject o, bool v) => o.SetValue(LowProperty, v);
    public static readonly DependencyProperty MainProperty = DependencyProperty.RegisterAttached("Main", typeof(bool), typeof(Look));
    public static bool GetMain(DependencyObject o) => (bool)o.GetValue(MainProperty);
    public static void SetMain(DependencyObject o, bool v) => o.SetValue(MainProperty, v);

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

/// <summary>Keys side by side: each gets what its words need, and the rest of the width in equal parts.</summary>
public sealed class KeyRow : Panel
{
    /// <summary>Between two keys.</summary>
    public double Gap { get; set; } = 10;

    private double[] _needs = [];

    private double Share(Size room, int at, int count) => Math.Max(0, _needs[at] + (room.Width - _needs.Sum()) / count);

    protected override Size MeasureOverride(Size room)
    {
        var shown = Shown();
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
