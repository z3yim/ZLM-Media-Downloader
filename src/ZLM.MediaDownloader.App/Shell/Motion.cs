using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace ZLM.MediaDownloader.App;

/// <summary>The app's few movements, each an answer to the user's action. All off when Windows' animation effects are off.</summary>
public static class Motion
{
    private static readonly IEasingFunction Ease = new CubicEase { EasingMode = EasingMode.EaseOut };
    private static bool On => SystemParameters.ClientAreaAnimation;

    /// <summary>Reveal="True": the element comes up into its place each time it appears.</summary>
    public static readonly DependencyProperty RevealProperty = Make("Reveal", (el, shown) =>
    {
        if (!shown || !On) return;
        var t = new TranslateTransform();
        el.RenderTransform = t;
        t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(8, 0, TimeSpan.FromMilliseconds(220)) { EasingFunction = Ease });
        el.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)) { EasingFunction = Ease });
    });
    public static void SetReveal(DependencyObject o, bool v) => o.SetValue(RevealProperty, v);

    /// <summary>Beam="True": a light that crosses the unlit stage while a link is read or a picture is on its way, and costs nothing the rest of the time.</summary>
    public static readonly DependencyProperty BeamProperty = Make("Beam", (el, shown) =>
    {
        var t = new TranslateTransform();
        el.RenderTransform = t;
        el.Opacity = shown && On ? 1 : 0;
        if (!shown || !On) return;
        el.Dispatcher.BeginInvoke(() =>
        {
            var w = el.RenderSize.Width;
            var run = new DoubleAnimation(-0.9 * w, 0.9 * w, TimeSpan.FromSeconds(1.5)) { RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
            Timeline.SetDesiredFrameRate(run, 40);
            if (el.IsVisible) t.BeginAnimation(TranslateTransform.XProperty, run);
        }, System.Windows.Threading.DispatcherPriority.Loaded);
    });
    public static void SetBeam(DependencyObject o, bool v) => o.SetValue(BeamProperty, v);

    /// <summary>Knob: where the knob of a switch stands, on or off. It slides when the user moves it.</summary>
    public static readonly DependencyProperty KnobProperty = DependencyProperty.RegisterAttached("Knob", typeof(bool), typeof(Motion), new PropertyMetadata(false, (d, e) =>
    {
        if (d is not FrameworkElement knob) return;
        if (knob.RenderTransform is not TranslateTransform { IsFrozen: false } at) knob.RenderTransform = at = new TranslateTransform();
        var x = e.NewValue is true ? 18 : 0;
        at.BeginAnimation(TranslateTransform.XProperty, On && knob.IsVisible ? new DoubleAnimation(x, TimeSpan.FromMilliseconds(170)) { EasingFunction = Ease } : null);
        at.X = x;
    }));
    public static void SetKnob(DependencyObject o, bool v) => o.SetValue(KnobProperty, v);

    /// <summary>Under the mouse: a little up and larger; pressed: a little smaller.</summary>
    public static void Lift(UIElement el, double y, double scale)
    {
        if (el.RenderTransform is not TransformGroup { IsFrozen: false } g) el.RenderTransform = g = new TransformGroup { Children = { new ScaleTransform(), new TranslateTransform() } };
        void Go(Animatable t, DependencyProperty p, double to) { if (On) t.BeginAnimation(p, new DoubleAnimation(to, TimeSpan.FromMilliseconds(140)) { EasingFunction = Ease }); else t.SetValue(p, to); }
        Go(g.Children[0], ScaleTransform.ScaleXProperty, scale);
        Go(g.Children[0], ScaleTransform.ScaleYProperty, scale);
        Go(g.Children[1], TranslateTransform.YProperty, y);
    }

    private static DependencyProperty Make(string name, Action<UIElement, bool> play) =>
        DependencyProperty.RegisterAttached(name, typeof(bool), typeof(Motion), new PropertyMetadata(false, (d, e) =>
        {
            if (d is not UIElement el || e.NewValue is not true) return;
            el.IsVisibleChanged += (_, v) => play(el, v.NewValue is true);
            if (el.IsVisible) play(el, true);
        }));
}
