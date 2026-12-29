using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace ZLM.MediaDownloader.App;

/// <summary>The app's few movements, each an answer to the user's action. All off when Windows' animation effects are off.</summary>
public static class Motion
{
    private static readonly IEasingFunction Ease = new CubicEase { EasingMode = EasingMode.EaseOut };
    private static bool On => SystemParameters.ClientAreaAnimation;

    /// <summary>Reveal="True": the element slides out from under what is above it each time it appears.</summary>
    public static readonly DependencyProperty RevealProperty = Make("Reveal", (el, shown) =>
    {
        if (!shown || !On) return;
        var t = new TranslateTransform();
        el.RenderTransform = t;
        t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-26, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = Ease });
        el.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.2, 1, TimeSpan.FromMilliseconds(260)) { EasingFunction = Ease });
    });
    public static void SetReveal(DependencyObject o, bool v) => o.SetValue(RevealProperty, v);

    /// <summary>Widen="True": the progress grows out of the key that was pressed (<see cref="FromEndProperty"/>: the second one) over the whole row.</summary>
    public static readonly DependencyProperty WidenProperty = Make("Widen", (el, shown) =>
    {
        if (!shown || !On) return;
        el.Dispatcher.BeginInvoke(() =>
        {
            double w = el.RenderSize.Width, h = el.RenderSize.Height;
            if (w <= 0) return;
            var from = (bool)el.GetValue(FromEndProperty) ? new Rect(w * 0.58, 0, w * 0.42, h) : new Rect(0, 0, w * 0.58, h);
            var clip = new RectangleGeometry(new Rect(0, 0, w, h));
            var grow = new RectAnimation(from, new Rect(0, 0, w, h), TimeSpan.FromMilliseconds(240)) { EasingFunction = Ease };
            grow.Completed += (_, _) => el.Clip = null; // the row may change its width later
            el.Clip = clip;
            clip.BeginAnimation(RectangleGeometry.RectProperty, grow);
        }, System.Windows.Threading.DispatcherPriority.Loaded);
    });
    public static void SetWiden(DependencyObject o, bool v) => o.SetValue(WidenProperty, v);
    public static readonly DependencyProperty FromEndProperty = DependencyProperty.RegisterAttached("FromEnd", typeof(bool), typeof(Motion));

    /// <summary>Scan="True": a thin light that runs along the slot while a link is read, and costs nothing the rest of the time.</summary>
    public static readonly DependencyProperty ScanProperty = Make("Scan", (el, shown) =>
    {
        var t = new TranslateTransform();
        el.RenderTransform = t;
        if (!shown || !On) return;
        el.Dispatcher.BeginInvoke(() =>
        {
            var w = el.RenderSize.Width;
            var run = new DoubleAnimation(-0.6 * w, 2.25 * w, TimeSpan.FromSeconds(1.3)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
            Timeline.SetDesiredFrameRate(run, 40);
            if (el.IsVisible) t.BeginAnimation(TranslateTransform.XProperty, run);
        }, System.Windows.Threading.DispatcherPriority.Loaded);
    });
    public static void SetScan(DependencyObject o, bool v) => o.SetValue(ScanProperty, v);

    /// <summary>Knob: where the knob of a switch stands, on or off. It slides when the user moves it.</summary>
    public static readonly DependencyProperty KnobProperty = DependencyProperty.RegisterAttached("Knob", typeof(bool), typeof(Motion), new PropertyMetadata(false, (d, e) =>
    {
        if (d is not FrameworkElement knob) return;
        if (knob.RenderTransform is not TranslateTransform { IsFrozen: false } at) knob.RenderTransform = at = new TranslateTransform();
        var x = e.NewValue is true ? 20 : 0;
        at.BeginAnimation(TranslateTransform.XProperty, On && knob.IsVisible ? new DoubleAnimation(x, TimeSpan.FromMilliseconds(170)) { EasingFunction = Ease } : null);
        at.X = x;
    }));
    public static void SetKnob(DependencyObject o, bool v) => o.SetValue(KnobProperty, v);

    private static DependencyProperty Make(string name, Action<UIElement, bool> play) =>
        DependencyProperty.RegisterAttached(name, typeof(bool), typeof(Motion), new PropertyMetadata(false, (d, e) =>
        {
            if (d is not UIElement el || e.NewValue is not true) return;
            el.IsVisibleChanged += (_, v) => play(el, v.NewValue is true);
            if (el.IsVisible) play(el, true);
        }));
}
