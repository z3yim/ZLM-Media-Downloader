using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// What a picture gives to its window: the light that fills the room (one for the dark look, one for the light one), the same picture with
/// the lights off, and its reflection on the floor. Small, made once per picture, so nothing is blurred while the window is drawn.
/// </summary>
public sealed record PictureLight(BitmapSource RoomDark, BitmapSource RoomLight, BitmapSource Dim, BitmapSource Mirror)
{
    /// <summary>Any thread; the picture is frozen.</summary>
    public static PictureLight Of(BitmapSource picture)
    {
        // 64 px on the short side stand for a room of about 700: a blur of 4 there is the design's 44
        var (room, w, h) = Pixels(picture, 64.0 / Math.Min(picture.PixelWidth, picture.PixelHeight));
        for (var i = 0; i < 3; i++) { Blur(room, w, h, 4, 4, w * 4); Blur(room, h, w, 4, w * 4, 4); }
        var (dim, dw, dh) = Pixels(picture, 640.0 / picture.PixelWidth);
        var (mirror, mw, mh) = Pixels(picture, 200.0 / picture.PixelWidth);
        return new(Picture(Light([.. room], 0.9, 1.5, 180), w, h), Picture(Light(room, 1.15, 1.3), w, h), Picture(Light(dim, 0.3, 0.35), dw, dh), Picture(mirror, mw, mh));
    }

    private static (byte[] Pixels, int Width, int Height) Pixels(BitmapSource p, double by)
    {
        by = Math.Min(by, 1);
        // at least one pixel each way, whatever its shape
        var small = new TransformedBitmap(p, new ScaleTransform(Math.Max(by, 1.0 / p.PixelWidth), Math.Max(by, 1.0 / p.PixelHeight)));
        var flat = new FormatConvertedBitmap(small, PixelFormats.Bgr32, null, 0);
        var px = new byte[flat.PixelWidth * flat.PixelHeight * 4];
        flat.CopyPixels(px, flat.PixelWidth * 4, 0);
        return (px, flat.PixelWidth, flat.PixelHeight);
    }

    private static BitmapSource Picture(byte[] px, int w, int h)
    {
        var b = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, px, w * 4);
        b.Freeze();
        return b;
    }

    /// <summary>One pass of a box blur along every line: <paramref name="count"/> pixels, <paramref name="step"/> bytes apart; the lines <paramref name="line"/> bytes apart.</summary>
    private static void Blur(byte[] px, int count, int lines, int radius, int step, int line)
    {
        var from = new byte[count];
        for (var y = 0; y < lines; y++)
            for (var c = 0; c < 3; c++)
            {
                var start = y * line + c;
                for (var x = 0; x < count; x++) from[x] = px[start + x * step];
                var sum = 0;
                for (var k = -radius; k <= radius; k++) sum += from[Math.Clamp(k, 0, count - 1)];
                for (var x = 0; x < count; x++)
                {
                    px[start + x * step] = (byte)(sum / (2 * radius + 1));
                    sum += from[Math.Min(x + radius + 1, count - 1)] - from[Math.Max(x - radius, 0)];
                }
            }
    }

    /// <summary>Brightness, then saturation, as CSS counts them (the design's own figures). <paramref name="most"/>: no brighter than this, or white words are lost on a white picture.</summary>
    private static byte[] Light(byte[] px, double bright, double colour, double most = 255)
    {
        for (var i = 0; i < px.Length; i += 4)
        {
            double b = Math.Min(255, px[i] * bright), g = Math.Min(255, px[i + 1] * bright), r = Math.Min(255, px[i + 2] * bright);
            var grey = (0.213 * r + 0.715 * g + 0.072 * b) * (1 - colour);
            (px[i], px[i + 1], px[i + 2]) = (B(grey + b * colour), B(grey + g * colour), B(grey + r * colour));
        }
        return px;
        byte B(double v) => (byte)Math.Clamp(v, 0, most);
    }
}

/// <summary>The ground of a window: the light of the picture on the stage, under a veil that keeps the words readable. Draws nothing without a picture (the app's own ground lies under it).</summary>
public sealed class Room : FrameworkElement
{
    private static DependencyProperty Make(string name, Type type, object? value, PropertyChangedCallback? changed = null) =>
        DependencyProperty.Register(name, type, typeof(Room), new FrameworkPropertyMetadata(value, FrameworkPropertyMetadataOptions.AffectsRender, changed));
    public static readonly DependencyProperty LightProperty = Make(nameof(Light), typeof(PictureLight), null, (d, e) =>
    {
        if (e.NewValue is not null && SystemParameters.ClientAreaAnimation && ((Room)d).IsVisible)
            ((Room)d).BeginAnimation(OpacityProperty, new DoubleAnimation(e.OldValue is null ? 0 : 0.4, 1, TimeSpan.FromMilliseconds(400)));
    });
    public static readonly DependencyProperty IsDarkProperty = Make(nameof(IsDark), typeof(bool), false);
    public static readonly DependencyProperty VeilProperty = Make(nameof(Veil), typeof(Brush), null);

    public PictureLight? Light { get => (PictureLight?)GetValue(LightProperty); set => SetValue(LightProperty, value); }
    public bool IsDark { get => (bool)GetValue(IsDarkProperty); set => SetValue(IsDarkProperty, value); }
    public Brush? Veil { get => (Brush?)GetValue(VeilProperty); set => SetValue(VeilProperty, value); }

    public Room()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
        SetResourceReference(IsDarkProperty, "IsDark");
        SetResourceReference(VeilProperty, "Veil");
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (Light is not { } light) return;
        var p = IsDark ? light.RoomDark : light.RoomLight;
        const double Beyond = 60; // the blur's own edge stays outside
        double w = ActualWidth + 2 * Beyond, h = ActualHeight + 2 * Beyond, by = Math.Max(w / p.PixelWidth, h / p.PixelHeight);
        var at = new Rect((ActualWidth - p.PixelWidth * by) / 2, (ActualHeight - p.PixelHeight * by) / 2, p.PixelWidth * by, p.PixelHeight * by);
        dc.DrawImage(p, at);
        dc.DrawRectangle(Veil, null, new Rect(RenderSize));
    }
}

/// <summary>
/// The light of a running download. On the picture: the part that has not arrived yet, with the lights off, and the bright edge between the two.
/// As the floor (<see cref="Floor"/>): the picture's reflection, lit as far as the picture is.
/// </summary>
public sealed class StageLight : FrameworkElement
{
    private static DependencyProperty Make(string name, Type type, object? value) =>
        DependencyProperty.Register(name, type, typeof(StageLight), new FrameworkPropertyMetadata(value, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty LightProperty = Make(nameof(Light), typeof(PictureLight), null);
    public static readonly DependencyProperty AtProperty = Make(nameof(At), typeof(double), -1.0);
    public static readonly DependencyProperty FromRightProperty = Make(nameof(FromRight), typeof(bool), false);
    public static readonly DependencyProperty IsDarkProperty = Make(nameof(IsDark), typeof(bool), false);

    public PictureLight? Light { get => (PictureLight?)GetValue(LightProperty); set => SetValue(LightProperty, value); }
    /// <summary>0 to 1, or less than 0 while nothing is downloaded.</summary>
    public double At { get => (double)GetValue(AtProperty); set => SetValue(AtProperty, value); }
    /// <summary>In Arabic the light comes from the right, where the line starts.</summary>
    public bool FromRight { get => (bool)GetValue(FromRightProperty); set => SetValue(FromRightProperty, value); }
    public bool IsDark { get => (bool)GetValue(IsDarkProperty); set => SetValue(IsDarkProperty, value); }
    public bool Floor { get; set; }
    /// <summary>The height of the picture that stands on this floor.</summary>
    public double PictureHeight { get => _high; set { if (_high == value) return; _high = value; InvalidateVisual(); } }
    private double _high;

    private static readonly Brush Glow = Lit(), Off = Solid("#B3000000");
    private static Brush Solid(string c) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c)); b.Freeze(); return b; }
    private static Brush Lit()
    {
        Color at = Color.FromArgb(0x80, 255, 255, 255), none = at with { A = 0 };
        var b = new LinearGradientBrush([new(none, 0), new(at with { A = 0x28 }, 0.25), new(at, 0.5), new(at with { A = 0x28 }, 0.75), new(none, 1)], default, new Point(1, 0));
        b.Freeze();
        return b;
    }

    public StageLight()
    {
        IsHitTestVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        SetResourceReference(IsDarkProperty, "IsDark");
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = Floor ? PictureHeight : ActualHeight;
        if (w < 1 || h < 1 || Light is not { } light) return;
        var p = Floor ? light.Mirror : light.Dim;
        var by = Math.Min(w / p.PixelWidth, h / p.PixelHeight);
        var whole = new Rect((w - p.PixelWidth * by) / 2, (h - p.PixelHeight * by) / 2, p.PixelWidth * by, p.PixelHeight * by); // whole, as the picture itself
        var lit = Math.Clamp(At, 0, 1) * w;
        var rest = new Rect(FromRight ? 0 : lit, 0, w - lit, h); // what has not arrived
        if (Floor)
        {
            byte strong = (byte)(IsDark ? 0xB3 : 0x33);
            var fade = new LinearGradientBrush(IsDark ? [new(Color.FromArgb(strong, 0, 0, 0), 0), new(Color.FromArgb((byte)(strong * 0.3), 0, 0, 0), 0.4), new(Color.FromArgb(0, 0, 0, 0), 0.88)]
                : [new(Color.FromArgb(strong, 0, 0, 0), 0), new(Color.FromArgb(0, 0, 0, 0), 0.55)], default, new Point(0, ActualHeight)) { MappingMode = BrushMappingMode.Absolute };
            dc.PushClip(new RectangleGeometry(new Rect(RenderSize)));
            dc.PushOpacityMask(fade);
            dc.PushTransform(new MatrixTransform(1, 0, 0, -1, 0, h));
            dc.DrawImage(p, whole);
            if (At >= 0) dc.DrawRectangle(Off, null, rest);
            dc.Pop(); dc.Pop(); dc.Pop();
            return;
        }
        if (At < 0) return;
        dc.PushClip(new RectangleGeometry(rest));
        dc.DrawImage(p, whole);
        dc.Pop();
        if (At is 0 or >= 1) return;
        var edge = FromRight ? w - lit : lit;
        dc.DrawRectangle(Glow, null, new Rect(edge - 22, 0, 44, h));
        dc.DrawRectangle(Brushes.White, null, new Rect(edge - 1, 0, 2, h));
    }
}
