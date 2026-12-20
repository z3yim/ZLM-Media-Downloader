using System.Windows;

namespace ZLM.MediaDownloader.App.Views;

public partial class HomeView
{
    public HomeView() => InitializeComponent();

    private void CloseWindow(object sender, RoutedEventArgs e) => Window.GetWindow(this)?.Close();
    private void MinimizeWindow(object sender, RoutedEventArgs e) { if (Window.GetWindow(this) is { } w) w.WindowState = WindowState.Minimized; }

    /// <summary>The progress grows out of the key that was pressed.</summary>
    private void Pressed(object sender, RoutedEventArgs e) => Run.SetValue(Motion.FromEndProperty, sender == AudioKey);
}
