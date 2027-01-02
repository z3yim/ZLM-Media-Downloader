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

    /// <summary>The height the whole window may have: the picture leaves room for the words and the keys.</summary>
    public double Room { set => Stage.Tallest = Math.Max(200, value - 320); }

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
}
