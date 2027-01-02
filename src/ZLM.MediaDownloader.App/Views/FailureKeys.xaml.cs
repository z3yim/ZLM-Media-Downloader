using System.Windows.Controls;

namespace ZLM.MediaDownloader.App.Views;

public partial class FailureKeys
{
    public FailureKeys() => InitializeComponent();

    /// <summary>A popup's keys never take the focus.</summary>
    public bool Compact { set { foreach (var key in Row.Children.OfType<Button>()) key.Focusable = !value; } }
}
