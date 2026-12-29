using System.Windows;
using System.Windows.Controls;
using ZLM.MediaDownloader.App.Views;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// The whole picture in its own proportions, and the words. A wide picture (first child, a
/// <see cref="MediaPicture"/>) takes the full width with the words (second child) under it; an upright or square one
/// stands where the line starts with the words beside it. What is on the picture (third child) gets the picture's own place. A wider window gives each of them a larger picture.
/// </summary>
public sealed class MediaLayout : Panel
{
    private const double Narrowest = 536, Upright = 320, Square = 280, Gap = 8;
    private Size _picture;

    protected override Size MeasureOverride(Size room)
    {
        var picture = (MediaPicture)Children[0];
        var zoom = Math.Max(1, room.Width / Narrowest);
        var width = picture.IsWide ? room.Width : Math.Round(Math.Min(Upright * picture.Ratio, Square) * zoom);
        _picture = new Size(width, Math.Round(width / picture.Ratio));
        picture.Measure(_picture);
        Children[2].Measure(_picture);
        var words = Children[1];
        words.Measure(picture.IsWide ? new Size(room.Width, double.PositiveInfinity) : new Size(room.Width - width - Gap, double.PositiveInfinity));
        return new Size(room.Width, picture.IsWide ? _picture.Height + Gap + words.DesiredSize.Height : Math.Max(_picture.Height, words.DesiredSize.Height));
    }

    protected override Size ArrangeOverride(Size size)
    {
        Children[0].Arrange(new Rect(_picture));
        Children[2].Arrange(new Rect(_picture));
        Children[1].Arrange(((MediaPicture)Children[0]).IsWide ? new Rect(0, _picture.Height + Gap, size.Width, size.Height - _picture.Height - Gap)
            : new Rect(_picture.Width + Gap, 0, size.Width - _picture.Width - Gap, size.Height));
        return size;
    }
}
