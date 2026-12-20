using System.Windows.Threading;

namespace ZLM.MediaDownloader.App.Views;

public partial class FailureCard
{
    public FailureCard()
    {
        InitializeComponent();
        IsVisibleChanged += (_, _) => { if (IsVisible) Dispatcher.BeginInvoke(() => BringIntoView(), DispatcherPriority.Loaded); };
    }
}
