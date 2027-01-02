using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App;

/// <summary>Visible when true / non-empty / > 0; with a parameter, when the value's text equals it (several: "a|b").</summary>
public sealed class VisibleIf : IValueConverter
{
    public bool Invert { get; set; }
    public object Convert(object? value, Type t, object? p, CultureInfo c)
    {
        var on = value switch
        {
            bool b => b,
            null => false,
            string s => s.Length > 0,
            int i => i > 0,
            _ => true,
        };
        if (p is string expected) on = expected.Split('|').Contains(value?.ToString());
        return on ^ Invert ? Visibility.Visible : Visibility.Collapsed;
    }
    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) => throw new NotSupportedException();
}

public sealed class Not : IValueConverter
{
    public object Convert(object? value, Type t, object? p, CultureInfo c) => value is not true;
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) => value is not true;
}

/// <summary>Segmented choices: IsChecked="{Binding Theme, Converter={StaticResource Is}, ConverterParameter=dark}".</summary>
public sealed class Is : IValueConverter
{
    public object Convert(object? value, Type t, object? p, CultureInfo c) => string.Equals(value?.ToString(), p?.ToString(), StringComparison.Ordinal);
    public object ConvertBack(object? value, Type t, object? p, CultureInfo c) => value is true ? p! : Binding.DoNothing;
}

/// <summary>A link → the supported site it belongs to ("youtube"), or null: shown while the link is typed, before it is read.</summary>
public sealed class SiteOf : IValueConverter
{
    public object? Convert(object? value, Type t, object? p, CultureInfo c) =>
        Core.Platform.Detect(value as string ?? "") is var pl && pl != Core.Platform.Other ? pl.Id : null;
    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>[a text, the app's direction] → the alignment that puts every line of the text where the app's lines start, whatever its own direction.</summary>
public sealed class StartSide : IMultiValueConverter
{
    public object Convert(object[] v, Type t, object? p, CultureInfo c) => v[1] is FlowDirection app && TextDir.Of(v[0] as string) != app ? TextAlignment.Right : TextAlignment.Left;
    public object[] ConvertBack(object v, Type[] t, object? p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>Right-to-left for text that starts in Arabic script, so a title's ellipsis and punctuation land on the right side.</summary>
public static class TextDir
{
    public static readonly DependencyProperty OfProperty = DependencyProperty.RegisterAttached("Of", typeof(string), typeof(TextDir), new PropertyMetadata(null, OnText));
    public static void SetOf(FrameworkElement e, string? text) => e.SetValue(OfProperty, text);
    public static string? GetOf(FrameworkElement e) => (string?)e.GetValue(OfProperty);

    // a tip takes the app's direction by itself: its text has one of its own, as the line it belongs to
    static TextDir() => EventManager.RegisterClassHandler(typeof(ToolTip), ToolTip.OpenedEvent, new RoutedEventHandler((o, _) => { if (o is ToolTip { Content: string text } tip) SetOf(tip, text); }));

    private static void OnText(DependencyObject d, DependencyPropertyChangedEventArgs a)
    {
        var e = (FrameworkElement)d;
        var dir = Of((string?)a.NewValue);
        // both values in turn: set to the value it already inherits, WPF skips its own note of the direction and draws the text the old way
        e.FlowDirection = dir == FlowDirection.RightToLeft ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
        e.FlowDirection = dir;
    }

    public static FlowDirection Of(string? text)
    {
        foreach (var ch in text ?? "")
        {
            if (ch is >= '\u0590' and <= '\u08FF' or >= '\uFB1D' and <= '\uFEFC') return FlowDirection.RightToLeft;
            if (char.IsLetter(ch)) return FlowDirection.LeftToRight;
        }
        return Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
    }
}

/// <summary>The arrow towards the side where the app's lines start, or, with a parameter, the one where they end.</summary>
public sealed class TowardsStart : System.Windows.Markup.MarkupExtension, IValueConverter
{
    public override object ProvideValue(IServiceProvider sp) => this;
    public object Convert(object? value, Type t, object? p, CultureInfo c) => Application.Current.FindResource(value is FlowDirection.RightToLeft == p is null ? "Ico.next" : "Ico.prev");
    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>Visible when every value is true: &lt;MultiBinding Converter="{local:AllOf}"&gt;.</summary>
public sealed class AllOf : System.Windows.Markup.MarkupExtension, IMultiValueConverter
{
    public override object ProvideValue(IServiceProvider sp) => this;
    public object Convert(object[] v, Type t, object? p, CultureInfo c) => v.All(x => x is true) ? Visibility.Visible : Visibility.Collapsed;
    public object[] ConvertBack(object v, Type[] t, object? p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>True when all the values are the same text.</summary>
public sealed class Same : System.Windows.Markup.MarkupExtension, IMultiValueConverter
{
    public override object ProvideValue(IServiceProvider sp) => this;
    public object Convert(object[] v, Type t, object? p, CultureInfo c) => v.Skip(1).All(x => Equals(x?.ToString(), v[0]?.ToString()));
    public object[] ConvertBack(object v, Type[] t, object? p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>{l:OneOf yes, no}: the resource named first when the value is true, else the second.</summary>
public sealed class OneOf(string yes, string no) : System.Windows.Markup.MarkupExtension, IValueConverter
{
    public override object ProvideValue(IServiceProvider sp) => this;
    public object Convert(object? value, Type t, object? p, CultureInfo c) => Application.Current.FindResource(value is true ? yes : no);
    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) => throw new NotSupportedException();
}
