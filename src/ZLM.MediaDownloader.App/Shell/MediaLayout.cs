using System.Windows;
using System.Windows.Controls;
using ZLM.MediaDownloader.App.Views;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// The stage: the whole picture in its own proportions, in the middle, and its reflection on the floor under it, which the words stand on. Children:
/// the shadow, the <see cref="MediaPicture"/>, the floor (<see cref="StageLight"/>) and what is on the picture. A wider window gives a larger picture.
/// </summary>
public sealed class MediaLayout : Panel
{
    /// <summary>The width these heights are for.</summary>
    public double Base { get; set; } = 528;
    /// <summary>The highest a wide or square picture, and an upright one, may be.</summary>
    public double High { get; set; } = 340;
    public double Upright { get; set; } = 372;
    /// <summary>The reflection, and how much of it the words stand on.</summary>
    public double Mirror { get; set; } = 60;
    public double Overlap { get; set; } = 34;
    /// <summary>The highest it may ever be: the screen has to hold the words and the keys too.</summary>
    public double Tallest { get => _tallest; set { if (_tallest == value) return; _tallest = value; InvalidateMeasure(); } }
    private double _tallest = double.PositiveInfinity;
    private const double Gap = 2;
    private Size _picture;

    protected override Size MeasureOverride(Size room)
    {
        var ratio = ((MediaPicture)Children[1]).Ratio;
        var zoom = Math.Max(1, room.Width / Base);
        var width = Math.Round(Math.Min(room.Width, Math.Min((ratio < 1 ? Upright : High) * zoom, Tallest) * ratio));
        _picture = new Size(width, Math.Round(width / ratio));
        Children[0].Measure(_picture);
        Children[1].Measure(_picture);
        ((StageLight)Children[2]).PictureHeight = _picture.Height;
        Children[2].Measure(new Size(width, Mirror));
        Children[3].Measure(_picture);
        return new Size(room.Width, _picture.Height + Gap + Mirror - Overlap);
    }

    protected override Size ArrangeOverride(Size size)
    {
        var at = new Rect(new Point(Math.Round((size.Width - _picture.Width) / 2), 0), _picture);
        foreach (var i in new[] { 0, 1, 3 }) Children[i].Arrange(at);
        Children[2].Arrange(new Rect(at.X, _picture.Height + Gap, _picture.Width, Mirror));
        return size;
    }
}
