using System.Windows;
using System.Windows.Controls;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App.Views;

/// <summary>Small windows built in code: they all follow the app language direction and theme brushes.</summary>
public static class DialogKit
{
    public static Window Make(string title, double width)
    {
        var w = new Window
        {
            Title = title, Width = width, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            FlowDirection = LocSource.Instance.FlowDirection, ShowInTaskbar = false,
        };
        w.SetResourceReference(Window.BackgroundProperty, "Surface");
        w.SetResourceReference(Window.ForegroundProperty, "Text");
        w.SetResourceReference(Window.FontFamilyProperty, "UiFont");
        w.FontSize = 14;
        if (Application.Current.MainWindow is { IsVisible: true } owner && owner != w) w.Owner = owner;
        else w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        return w;
    }

    public static TextBlock Text(string s, bool muted = false)
    {
        var t = new TextBlock { Text = s, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
        if (muted) t.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
        return t;
    }

    public static StackPanel Buttons(params Button[] buttons)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        foreach (var b in buttons) { b.Margin = new Thickness(8, 0, 0, 0); b.MinWidth = 96; p.Children.Add(b); }
        return p;
    }

    public static Button Button(string text, bool primary = false)
    {
        var b = new Button { Content = text, Padding = new Thickness(14, 6, 14, 6) };
        if (primary) b.Style = (Style)Application.Current.FindResource("PrimaryButton");
        return b;
    }
}

/// <summary>Explicit, per-download consent before yt-dlp may read a browser's cookies. ZLM never stores them.</summary>
public static class CookiesDialog
{
    public static readonly string[] Browsers = ["firefox", "chrome", "edge", "brave", "opera", "vivaldi", "chromium"];

    public static string? Ask()
    {
        var w = DialogKit.Make(Loc.T("cookies.title"), 480);
        var combo = new ComboBox { ItemsSource = Browsers, SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 12) };
        AutomationProperties(combo, "CookiesBrowser");
        var ok = DialogKit.Button(Loc.T("cookies.allow"), primary: true);
        var no = DialogKit.Button(Loc.T("common.cancel"));
        string? result = null;
        ok.Click += (_, _) => { result = (string)combo.SelectedItem; w.DialogResult = true; };
        no.Click += (_, _) => w.DialogResult = false;
        no.IsCancel = true;
        w.Content = new StackPanel
        {
            Margin = new Thickness(20),
            Children = { DialogKit.Text(Loc.T("cookies.body")), DialogKit.Text(Loc.T("cookies.note"), true), combo, DialogKit.Buttons(no, ok) },
        };
        return w.ShowDialog() == true ? result : null;
    }

    private static void AutomationProperties(FrameworkElement e, string id) => System.Windows.Automation.AutomationProperties.SetAutomationId(e, id);
}
