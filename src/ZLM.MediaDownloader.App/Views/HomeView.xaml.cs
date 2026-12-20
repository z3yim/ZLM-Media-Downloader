using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ZLM.MediaDownloader.App.ViewModels;

namespace ZLM.MediaDownloader.App.Views;

public partial class HomeView
{
    public HomeView()
    {
        InitializeComponent();
        // on a short screen (1280x720 at 150%) the title takes one line instead of two, so the buttons stay in view
        SizeChanged += (_, e) => Resources["TitleHeight"] = e.NewSize.Height < 500 ? 33.0 : 66.0;
    }

    private void CloseSettings(object sender, MouseButtonEventArgs e) { if (DataContext is MainViewModel vm) vm.ShowSettings = false; }

    /// <summary>Rounded corners on the stage and the settings sheet at any size (a Border's CornerRadius does not clip its content).</summary>
    private void KeepRounded(object sender, SizeChangedEventArgs e) =>
        ((Border)sender).Clip = new RectangleGeometry(new Rect(e.NewSize), ((Border)sender).CornerRadius.TopLeft, ((Border)sender).CornerRadius.TopLeft);
}
