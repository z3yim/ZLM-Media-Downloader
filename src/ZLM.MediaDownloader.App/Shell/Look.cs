using System.Windows;
using System.Windows.Controls;

namespace ZLM.MediaDownloader.App;

/// <summary>local:Look.Corner: the corner radius of a button drawn by the shared template (Themes/Styles.xaml).</summary>
public static class Look
{
    public static readonly DependencyProperty CornerProperty = DependencyProperty.RegisterAttached("Corner", typeof(CornerRadius), typeof(Look), new PropertyMetadata(new CornerRadius(5)));
    public static CornerRadius GetCorner(DependencyObject o) => (CornerRadius)o.GetValue(CornerProperty);
    public static void SetCorner(DependencyObject o, CornerRadius v) => o.SetValue(CornerProperty, v);
}

/// <summary>The keys along the lower edge: those that are shown share the width, the first (the main one) taking the larger part.</summary>
public sealed class KeyRow : Panel
{
    /// <summary>The main key's part, where every other key has 1.</summary>
    public double Main { get; set; } = 1.4;

    /// <summary>With three keys: each gets what its words need, and the rest of the width in equal parts.</summary>
    public bool FitThree { get; set; }

    private double[] _needs = [];

    private double Share(Size room, int at, int count) => FitThree && count == 3 ? Math.Max(0, _needs[at] + (room.Width - _needs.Sum()) / 3) : room.Width * (at == 0 ? Main : 1) / (count - 1 + Main);

    protected override Size MeasureOverride(Size room)
    {
        var shown = Shown();
        if (FitThree && shown.Length == 3)
            _needs = [.. shown.Select(k => { k.Measure(new Size(double.PositiveInfinity, room.Height)); return k.DesiredSize.Width; })];
        foreach (var (key, i) in shown.Select((k, i) => (k, i))) key.Measure(new Size(Share(room, i, shown.Length), room.Height));
        return new Size(room.Width, shown.Length == 0 ? 0 : shown.Max(k => k.DesiredSize.Height));
    }

    protected override Size ArrangeOverride(Size size)
    {
        var shown = Shown();
        var x = 0.0;
        for (var i = 0; i < shown.Length; i++)
        {
            var end = i == shown.Length - 1 ? size.Width : Math.Round(x + Share(size, i, shown.Length)); // on whole pixels, with no gap between two keys
            shown[i].Arrange(new Rect(x, 0, end - x, size.Height));
            x = end;
        }
        return size;
    }

    private UIElement[] Shown() => InternalChildren.Cast<UIElement>().Where(c => c.Visibility == Visibility.Visible).ToArray();
}
