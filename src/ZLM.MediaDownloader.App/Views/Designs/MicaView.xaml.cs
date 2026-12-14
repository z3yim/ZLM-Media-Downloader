using System.Windows.Input;

namespace ZLM.MediaDownloader.App.Views.Designs;

public partial class MicaView
{
    public MicaView() => InitializeComponent();
    private void CloseSettings(object sender, MouseButtonEventArgs e) => Designs.CloseSettings(this);
}
