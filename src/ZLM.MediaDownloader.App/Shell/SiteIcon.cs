using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// &lt;local:SiteIcon Site="youtube" Width="20" Height="20"/&gt;: the ZLM pictogram for a supported site (Themes/Brand.xaml
/// Site.*), drawn in the colour of the text around it. Original drawings, not the sites' logos. Draws nothing for any other site.
/// </summary>
public sealed class SiteIcon : Viewbox
{
    public static readonly DependencyProperty SiteProperty = DependencyProperty.Register(nameof(Site), typeof(string), typeof(SiteIcon),
        new PropertyMetadata(null, (d, _) => ((SiteIcon)d).Update()));

    public string? Site { get => (string?)GetValue(SiteProperty); set => SetValue(SiteProperty, value); }

    private readonly System.Windows.Shapes.Path _glyph = new() { Style = (Style)Application.Current.FindResource("Glyph") };

    public SiteIcon() => Child = _glyph;

    private void Update()
    {
        // Visibility is left to the XAML: an unknown site just draws nothing
        var p = Core.Platform.ById(Site);
        _glyph.Data = p == Core.Platform.Other ? null : Application.Current?.TryFindResource("Site." + p.Id) as System.Windows.Media.Geometry;
        AutomationProperties.SetName(this, p == Core.Platform.Other ? "" : p.Name);
    }
}
