using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using ZLM.MediaDownloader.Core;

namespace ZLM.MediaDownloader.App.Views;

public partial class MediaPicture
{
    private static DependencyProperty Make(string name, Type type, object? value, PropertyChangedCallback? changed = null) =>
        DependencyProperty.Register(name, type, typeof(MediaPicture), new FrameworkPropertyMetadata(value, changed));

    public static readonly DependencyProperty UrlProperty = Make(nameof(Url), typeof(string), null);
    public static readonly DependencyProperty SiteProperty = Make(nameof(Site), typeof(string), null);
    public static readonly DependencyProperty ShapeProperty = Make(nameof(Shape), typeof(double), 16 / 9.0, Reshape);
    public static readonly DependencyProperty KeepShapeProperty = Make(nameof(KeepShape), typeof(bool), false, Reshape);
    public static readonly DependencyProperty LoadedPictureProperty = Make(nameof(LoadedPicture), typeof(ImageSource), null, (d, e) => { Reshape(d, e); _ = ((MediaPicture)d).LightAsync(e.NewValue as BitmapSource); });
    // the loader sets the picture before it ends: an end without one means that there is none, and the light of the one before goes too
    private static readonly DependencyProperty LoadingPictureProperty = Make("LoadingPicture", typeof(bool), false, (d, e) => { if (e.NewValue is false && ((MediaPicture)d).Picture.Source is null) ((MediaPicture)d).Light = null; });
    public static readonly DependencyProperty RatioProperty = DependencyProperty.Register(nameof(Ratio), typeof(double), typeof(MediaPicture),
        new FrameworkPropertyMetadata(16 / 9.0, FrameworkPropertyMetadataOptions.AffectsParentMeasure));
    public static readonly DependencyProperty LightProperty = Make(nameof(Light), typeof(PictureLight), null);
    public static readonly DependencyProperty RunningProperty = Make(nameof(Running), typeof(bool), false, Move);
    public static readonly DependencyProperty PercentProperty = Make(nameof(Percent), typeof(double), 0.0, Move);
    public static readonly DependencyProperty AtProperty = Make(nameof(At), typeof(double), -1.0);
    public static readonly DependencyProperty FromRightProperty = Make(nameof(FromRight), typeof(bool), false);

    public string? Url { get => (string?)GetValue(UrlProperty); set => SetValue(UrlProperty, value); }
    public string? Site { get => (string?)GetValue(SiteProperty); set => SetValue(SiteProperty, value); }
    /// <summary>The video's width ÷ height: the room kept until the picture itself is there.</summary>
    public double Shape { get => (double)GetValue(ShapeProperty); set => SetValue(ShapeProperty, value); }
    /// <summary>A set: the frame stays as <see cref="Shape"/> says, and every picture is shown whole inside it.</summary>
    public bool KeepShape { get => (bool)GetValue(KeepShapeProperty); set => SetValue(KeepShapeProperty, value); }
    /// <summary>The picture's own width ÷ height.</summary>
    public double Ratio { get => (double)GetValue(RatioProperty); private set => SetValue(RatioProperty, value); }
    /// <summary>What the picture gives to the room and the floor; null until it is there.</summary>
    public PictureLight? Light { get => (PictureLight?)GetValue(LightProperty); private set => SetValue(LightProperty, value); }
    /// <summary>The picture that is shown, if any: only then something casts a shadow.</summary>
    public ImageSource? LoadedPicture => (ImageSource?)GetValue(LoadedPictureProperty);
    /// <summary>A download runs: the picture is lit as far as it has come (<see cref="Percent"/>, 0 to 100).</summary>
    public bool Running { get => (bool)GetValue(RunningProperty); set => SetValue(RunningProperty, value); }
    public double Percent { get => (double)GetValue(PercentProperty); set => SetValue(PercentProperty, value); }
    /// <summary>Where the light ends now (<see cref="StageLight.At"/>).</summary>
    public double At { get => (double)GetValue(AtProperty); private set => SetValue(AtProperty, value); }
    public bool FromRight { get => (bool)GetValue(FromRightProperty); private set => SetValue(FromRightProperty, value); }

    public MediaPicture()
    {
        InitializeComponent();
        SetBinding(LoadedPictureProperty, new Binding("Source") { Source = Picture });
        SetBinding(LoadingPictureProperty, new Binding { Path = new PropertyPath(ThumbLoader.LoadingProperty), Source = Picture });
    }

    private static void Reshape(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var p = (MediaPicture)d;
        p.Ratio = !p.KeepShape && p.GetValue(LoadedPictureProperty) is BitmapSource { PixelHeight: > 0 } b ? (double)b.PixelWidth / b.PixelHeight : p.Shape > 0 ? p.Shape : 1;
    }

    private async Task LightAsync(BitmapSource? picture)
    {
        if (picture is null) return; // the next item of a set is on its way: the room keeps its light until it is there
        try
        {
            var light = await Task.Run(() => PictureLight.Of(picture));
            if (Picture.Source == picture) Light = light;
        }
        catch (Exception e) when (e is NotSupportedException or ArgumentException or InvalidOperationException or OverflowException or System.Runtime.InteropServices.COMException)
        {
            Light = null; // the picture is shown all the same, in the app's own room
            FileLog.Info("No light from this picture: " + e.Message);
        }
    }

    private static void Move(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var p = (MediaPicture)d;
        p.FromRight = Localization.Loc.IsRtl;
        var to = p.Running ? Math.Clamp(p.Percent / 100, 0, 1) : -1;
        if (to > p.At && p.At >= 0 && p.IsVisible && SystemParameters.ClientAreaAnimation)
        {
            var go = new DoubleAnimation(to, TimeSpan.FromMilliseconds(180));
            Timeline.SetDesiredFrameRate(go, 30);
            p.BeginAnimation(AtProperty, go);
            return;
        }
        p.BeginAnimation(AtProperty, null);
        p.At = to;
    }
}
