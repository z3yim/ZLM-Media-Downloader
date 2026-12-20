using System.Windows.Controls;

namespace ZLM.MediaDownloader.App.Views;

/// <summary>What failed, why, and the actions that help: the same card on the screen and in the popups.</summary>
public partial class FailureCard
{
    public FailureCard()
    {
        InitializeComponent();
        // a window scrolled down (a small one) comes back up to what failed and its Retry
        IsVisibleChanged += (_, _) => { if (IsVisible) Dispatcher.BeginInvoke(() => BringIntoView(), System.Windows.Threading.DispatcherPriority.Loaded); };
    }

    /// <summary>In a popup: a long text scrolls instead of growing the window off the screen, and no button takes the focus.</summary>
    public bool Compact
    {
        set
        {
            Words.MaxHeight = value ? 118 : double.PositiveInfinity;
            if (value) { Card.CornerRadius = new(14); Card.Padding = new(13, 12, 13, 12); }
            foreach (var b in Actions.Children.OfType<Button>()) b.Focusable = !value;
        }
    }
}
