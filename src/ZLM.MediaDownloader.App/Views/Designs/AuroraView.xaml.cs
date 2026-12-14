using System.Windows.Input;

namespace ZLM.MediaDownloader.App.Views.Designs;

public partial class AuroraView
{
    public AuroraView() => InitializeComponent();
    private void CloseSettings(object sender, MouseButtonEventArgs e) => Designs.CloseSettings(this);
}
