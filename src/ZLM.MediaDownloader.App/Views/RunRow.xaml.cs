using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace ZLM.MediaDownloader.App.Views;

public partial class RunRow
{
    public RunRow() => InitializeComponent();

    /// <summary>The smaller row of a popup, which never takes the focus.</summary>
    public bool Compact
    {
        set
        {
            if (!value) return;
            Row.Height = Stop.Width = 40;
            Row.SetResourceReference(Panel.BackgroundProperty, "Slot");
            Words.Margin = new Thickness(14, 0, 10, 0);
            (Number.FontSize, Number.MinWidth, Stage.FontSize, Bytes.FontSize) = (15, 40, 12, 11);
            Cancel.Focusable = false;
            AutomationProperties.SetAutomationId(Cancel, "PopupCancel");
        }
    }
}
