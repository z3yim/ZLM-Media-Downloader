using System.Windows;
using System.Windows.Controls;

namespace ZLM.MediaDownloader.App.Views;

public partial class SettingsPanel
{
    public SettingsPanel() => InitializeComponent();

    /// <summary>One section is open at a time, so the list stays short.</summary>
    private void Opened(object sender, RoutedEventArgs e)
    {
        foreach (var other in Sections.Children.OfType<Expander>().Where(x => x != sender)) other.IsExpanded = false;
    }
}
