using System.Windows;
using System.Windows.Automation;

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
            Row.MinHeight = 42;
            Row.Margin = default;
            (Cancel.Width, Cancel.Height) = (34, 34);
            Cross.Width = Cross.Height = 16;
            (Number.FontSize, Number.MinWidth, Number.Margin) = (24, 58, new Thickness(0, 0, 12, 0));
            // beside the stage there is no room for both sizes: they go before the speed and wrap
            Top.Children.Remove(Bytes);
            Facts.Children.Insert(0, Bytes);
            Bytes.Margin = new Thickness(0, 0, 10, 0);
            Cancel.Focusable = false;
            AutomationProperties.SetAutomationId(Cancel, "PopupCancel");
        }
    }
}
