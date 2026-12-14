using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// local:Motion.Reveal="True": the element fades and rises a few pixels each time it appears (the result card, the
/// progress, the settings sheet). Answers the user's action only; off when Windows' animation effects are off.
/// </summary>
public static class Motion
{
    public static readonly DependencyProperty RevealProperty =
        DependencyProperty.RegisterAttached("Reveal", typeof(bool), typeof(Motion), new PropertyMetadata(false, OnReveal));
    public static bool GetReveal(DependencyObject o) => (bool)o.GetValue(RevealProperty);
    public static void SetReveal(DependencyObject o, bool v) => o.SetValue(RevealProperty, v);

    /// <summary>Distance it rises from; a negative value slides in from the side (settings drawer).</summary>
    public static readonly DependencyProperty FromProperty =
        DependencyProperty.RegisterAttached("From", typeof(double), typeof(Motion), new PropertyMetadata(10.0));
    public static double GetFrom(DependencyObject o) => (double)o.GetValue(FromProperty);
    public static void SetFrom(DependencyObject o, double v) => o.SetValue(FromProperty, v);

    public static readonly DependencyProperty HorizontalProperty =
        DependencyProperty.RegisterAttached("Horizontal", typeof(bool), typeof(Motion), new PropertyMetadata(false));
    public static bool GetHorizontal(DependencyObject o) => (bool)o.GetValue(HorizontalProperty);
    public static void SetHorizontal(DependencyObject o, bool v) => o.SetValue(HorizontalProperty, v);

    private static void OnReveal(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement el || e.NewValue is not true) return;
        el.IsVisibleChanged += (_, v) => { if (v.NewValue is true) Play(el); };
        if (el.IsVisible) Play(el);
    }

    private static void Play(UIElement el)
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var t = new TranslateTransform();
        el.RenderTransform = t;
        var from = GetFrom(el);
        t.BeginAnimation(GetHorizontal(el) ? TranslateTransform.XProperty : TranslateTransform.YProperty,
            new DoubleAnimation(from, 0, TimeSpan.FromMilliseconds(320)) { EasingFunction = ease });
        el.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease });
    }
}
