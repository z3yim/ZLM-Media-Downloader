using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// &lt;local:SiteIcon Site="youtube" Width="32" Height="32"/&gt;: the ZLM pictogram for a supported site (Themes/Brand.xaml Site.*)
/// on a tile tinted with its ZLM colour (Shell/Theme.cs Site.*.Ink / .Tile). Original drawings, not the sites' logos.
/// Draws nothing for any other site.
/// </summary>
public sealed class SiteIcon : Border
{
    public static readonly DependencyProperty SiteProperty = DependencyProperty.Register(nameof(Site), typeof(string), typeof(SiteIcon),
        new PropertyMetadata(null, (d, _) => ((SiteIcon)d).Update()));

    public string? Site { get => (string?)GetValue(SiteProperty); set => SetValue(SiteProperty, value); }

    /// <summary>On the dark stage, which looks the same in both themes: white.</summary>
    public bool OnStage { get; set { field = value; Update(); } }

    private readonly System.Windows.Shapes.Path _back = new() { Width = 24, Height = 24, Opacity = 0.34 };
    private readonly System.Windows.Shapes.Path _glyph = new()
    {
        Width = 24, Height = 24, StrokeThickness = 1.7,
        StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
    };

    private static readonly Brush StageTile = MakeTile();
    private static SolidColorBrush MakeTile() { var b = new SolidColorBrush(Color.FromArgb(0x2E, 255, 255, 255)); b.Freeze(); return b; }

    public SiteIcon()
    {
        Child = new Viewbox { Child = new Grid { Children = { _back, _glyph } } };
        FlowDirection = FlowDirection.LeftToRight; // drawings are never mirrored in Arabic
        Update();
    }

    private void Update()
    {
        var p = Core.Platform.ById(Site);
        // Visibility is left to the XAML (bindings such as HasMedia): an unknown site just draws nothing
        if (p == Core.Platform.Other) { _back.Data = _glyph.Data = null; ClearValue(BackgroundProperty); ClearValue(ToolTipProperty); return; }
        _back.Data = Application.Current?.TryFindResource($"Site.{p.Id}.Back") as Geometry;
        _glyph.Data = Application.Current?.TryFindResource("Site." + p.Id) as Geometry;
        if (OnStage) { _back.Fill = _glyph.Fill = _glyph.Stroke = Brushes.White; Background = StageTile; }
        else
        {
            foreach (var path in new[] { _back, _glyph }) path.SetResourceReference(Shape.FillProperty, $"Site.{p.Id}.Ink");
            _glyph.SetResourceReference(Shape.StrokeProperty, $"Site.{p.Id}.Ink");
            SetResourceReference(BackgroundProperty, $"Site.{p.Id}.Tile");
        }
        ToolTip = p.Name;
        AutomationProperties.SetName(this, p.Name);
        UpdateShape();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo info)
    {
        base.OnRenderSizeChanged(info);
        UpdateShape();
    }

    // the tile keeps the same proportions at every size: a soft square, the drawing at 68% of it
    private void UpdateShape()
    {
        var w = ActualWidth > 0 ? ActualWidth : Width;
        if (double.IsNaN(w) || w <= 0) return;
        CornerRadius = new CornerRadius(w * 0.3);
        Padding = new Thickness(w * 0.16);
    }
}
