using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ZLM.MediaDownloader.App.Views.Designs;

public partial class StudioView
{
    public StudioView() => InitializeComponent();
    private void CloseSettings(object sender, MouseButtonEventArgs e) => Designs.CloseSettings(this);

    /// <summary>Rounded corners on the picture at any size (a Border's CornerRadius does not clip its content).</summary>
    private void KeepRounded(object sender, SizeChangedEventArgs e) =>
        ((Border)sender).Clip = new RectangleGeometry(new Rect(e.NewSize), 14, 14);
}
