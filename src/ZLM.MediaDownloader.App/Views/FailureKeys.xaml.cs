using System.Windows;
using System.Windows.Controls;

namespace ZLM.MediaDownloader.App.Views;

public partial class FailureKeys
{
    public FailureKeys() => InitializeComponent();

    /// <summary>The smaller keys of a popup.</summary>
    public bool Compact
    {
        set
        {
            if (!value) return;
            Row.Main = 1.2;
            foreach (var (key, i) in Row.Children.OfType<Button>().Select((k, i) => (k, i))) key.Style = (Style)FindResource(i == 0 ? "PopMainKey" : "PopQuietKey");
            foreach (var icon in Row.Children.OfType<Button>().SelectMany(k => ((DockPanel)k.Content).Children.OfType<LineIcon>())) icon.Width = icon.Height = 18;
            ((DockPanel)((Button)Row.Children[1]).Content).Children.Remove(Optional); // no room: the words above say it
        }
    }
}
