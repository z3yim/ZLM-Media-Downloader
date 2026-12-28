using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using ZLM.MediaDownloader.App.ViewModels;

namespace ZLM.MediaDownloader.App.Views;

public partial class HomeView
{
    public HomeView()
    {
        InitializeComponent();
        Loaded += (_, _) => Window.GetWindow(this)!.PreviewKeyDown += Keys;
    }

    /// <summary>← and → go through a set, wherever the keyboard is except in a text field.</summary>
    private void Keys(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Left or Key.Right) || Keyboard.Modifiers != ModifierKeys.None || Keyboard.FocusedElement is TextBoxBase || DataContext is not MainViewModel { ShowSettings: false, Screen: { IsSet: true, HasMedia: true } s }) return;
        ICommand go = e.Key == Key.Right != Localization.Loc.IsRtl ? s.NextCommand : s.PreviousCommand;
        if (go.CanExecute(null)) go.Execute(null);
        e.Handled = true;
    }

    private void CloseWindow(object sender, RoutedEventArgs e) => Window.GetWindow(this)?.Close();
    private void MinimizeWindow(object sender, RoutedEventArgs e) { if (Window.GetWindow(this) is { } w) w.WindowState = WindowState.Minimized; }

    /// <summary>The progress grows out of the key that was pressed.</summary>
    private void Pressed(object sender, RoutedEventArgs e) => Run.SetValue(Motion.FromEndProperty, sender == AudioKey || sender == SetKey);
}
