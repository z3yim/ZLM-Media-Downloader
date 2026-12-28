using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ZLM.MediaDownloader.App.Views;

public partial class MediaPicture
{
    private static DependencyProperty Make(string name, Type type, object? value, PropertyChangedCallback? changed = null) =>
        DependencyProperty.Register(name, type, typeof(MediaPicture), new FrameworkPropertyMetadata(value, changed));

    public static readonly DependencyProperty UrlProperty = Make(nameof(Url), typeof(string), null);
    public static readonly DependencyProperty SiteProperty = Make(nameof(Site), typeof(string), null);
    public static readonly DependencyProperty ShapeProperty = Make(nameof(Shape), typeof(double), 16 / 9.0, Reshape);
    public static readonly DependencyProperty KeepShapeProperty = Make(nameof(KeepShape), typeof(bool), false, Reshape);
    private static readonly DependencyProperty LoadedPictureProperty = Make("LoadedPicture", typeof(ImageSource), null, Reshape);
    public static readonly DependencyProperty RatioProperty = DependencyProperty.Register(nameof(Ratio), typeof(double), typeof(MediaPicture),
        new FrameworkPropertyMetadata(16 / 9.0, FrameworkPropertyMetadataOptions.AffectsParentMeasure));
    public static readonly DependencyProperty IsWideProperty = Make(nameof(IsWide), typeof(bool), true);

    public string? Url { get => (string?)GetValue(UrlProperty); set => SetValue(UrlProperty, value); }
    public string? Site { get => (string?)GetValue(SiteProperty); set => SetValue(SiteProperty, value); }
    /// <summary>The video's width ÷ height: the room kept until the picture itself is there.</summary>
    public double Shape { get => (double)GetValue(ShapeProperty); set => SetValue(ShapeProperty, value); }
    /// <summary>A set: the frame stays as <see cref="Shape"/> says, and every picture is shown whole inside it.</summary>
    public bool KeepShape { get => (bool)GetValue(KeepShapeProperty); set => SetValue(KeepShapeProperty, value); }
    /// <summary>The picture's own width ÷ height.</summary>
    public double Ratio { get => (double)GetValue(RatioProperty); private set { IsWide = value >= 1.2; SetValue(RatioProperty, value); } }
    /// <summary>Wider than it is high: the words go under it, not beside it.</summary>
    public bool IsWide { get => (bool)GetValue(IsWideProperty); private set => SetValue(IsWideProperty, value); }

    public MediaPicture()
    {
        InitializeComponent();
        SetBinding(LoadedPictureProperty, new Binding("Source") { Source = Picture });
    }

    private static void Reshape(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var p = (MediaPicture)d;
        p.Ratio = !p.KeepShape && p.GetValue(LoadedPictureProperty) is BitmapSource { PixelHeight: > 0 } b ? (double)b.PixelWidth / b.PixelHeight : p.Shape > 0 ? p.Shape : 1;
    }
}
