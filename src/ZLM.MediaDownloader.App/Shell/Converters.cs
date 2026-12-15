using System.Globalization;
using System.Windows;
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

/// <summary>0–100 → 0–1 (progress fills drawn with a ScaleTransform or a gradient stop).</summary>
public sealed class Fraction : IValueConverter
{
    public object Convert(object? value, Type t, object? p, CultureInfo c) => value is double d ? Math.Clamp(d / 100, 0, 1) : 0.0;
    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>"youtube" → "YouTube". Sites are named in text, not by their logos (their brand terms do not grant logo use, 2026-12-15).</summary>
public sealed class PlatformName : IValueConverter
{
    public object? Convert(object? value, Type t, object? p, CultureInfo c) =>
        Core.Platform.ById(value as string) is var pl && pl != Core.Platform.Other ? pl.Name : null;
    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>Right-to-left for text that starts in Arabic script, so a title's ellipsis and punctuation land on the right side.</summary>
public sealed class TextDir : IValueConverter
{
    public object Convert(object? value, Type t, object? p, CultureInfo c)
    {
        if (value is string s)
            foreach (var ch in s)
            {
                if (ch is >= '֐' and <= 'ࣿ' or >= 'יִ' and <= 'ﻼ') return FlowDirection.RightToLeft;
                if (char.IsLetter(ch)) return FlowDirection.LeftToRight;
            }
        return Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
    }
    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) => throw new NotSupportedException();
}
