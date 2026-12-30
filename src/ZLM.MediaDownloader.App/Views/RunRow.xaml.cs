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
            Row.Height = 36;
            Stop.Width = 38;
            Cross.Width = Cross.Height = 18;
            Words.Margin = new Thickness(13, 0, 47, 0);
            (Number.FontSize, Number.MinWidth, Stage.FontSize, Bytes.FontSize) = (15, 40, 12, 11);
            Cancel.Focusable = false;
            AutomationProperties.SetAutomationId(Cancel, "PopupCancel");
        }
    }
}
