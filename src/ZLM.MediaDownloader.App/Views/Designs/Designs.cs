using System.Windows;
using System.Windows.Controls;
using ZLM.MediaDownloader.App.ViewModels;

namespace ZLM.MediaDownloader.App.Views.Designs;

/// <summary>Creates only the active design's view: the other two are never loaded.</summary>
public static class Designs
{
    public static UserControl Create(string design) => design switch
    {
        "mica" => new MicaView(),
        "studio" => new StudioView(),
        _ => new AuroraView(),
    };

    public static void CloseSettings(FrameworkElement view) { if (view.DataContext is MainViewModel vm) vm.ShowSettings = false; }
}
