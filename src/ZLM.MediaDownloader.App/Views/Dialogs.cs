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
            FlowDirection = LocSource.Instance.FlowDirection, ShowInTaskbar = false, Style = (Style)Application.Current.FindResource("Dialog"),
        };
        w.SetResourceReference(Window.BackgroundProperty, "Surface");
        w.SetResourceReference(Window.ForegroundProperty, "Text");
        w.SetResourceReference(Window.FontFamilyProperty, "UiFont");
        w.SetResourceReference(Window.FontSizeProperty, "FsBody");
        if (Application.Current.MainWindow is { IsVisible: true } owner && owner != w) w.Owner = owner;
        else w.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        return w;
    }

    public static TextBlock Text(string s, bool muted = false)
    {
        var t = new TextBlock { Text = s, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
        t.SetResourceReference(TextBlock.LineHeightProperty, "LhBody");
        if (muted) t.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
        return t;
    }

    public static Button Link(string text) =>
        new() { Content = text, Style = (Style)Application.Current.FindResource("LinkButton"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(-6, 0, 0, 8) };

    public static StackPanel Buttons(params Button[] buttons)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        foreach (var b in buttons) { b.Margin = new Thickness(8, 0, 0, 0); b.MinWidth = 96; p.Children.Add(b); }
        return p;
    }

    public static Button Button(string text, bool primary = false) =>
        new() { Content = text, Style = (Style)Application.Current.FindResource(primary ? "PrimaryButton" : "Btn") };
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
            Margin = new Thickness(16, 14, 16, 16),
            Children = { DialogKit.Text(Loc.T("cookies.body")), DialogKit.Text(Loc.T("cookies.note"), true), combo, DialogKit.Buttons(no, ok) },
        };
        return w.ShowDialog() == true ? result : null;
    }

    private static void AutomationProperties(FrameworkElement e, string id) => System.Windows.Automation.AutomationProperties.SetAutomationId(e, id);
}

/// <summary>ZLM-LEGAL-1: the first-run consent and an offline viewer for the files in legal\ next to the app.</summary>
public static class LegalDialogs
{
    private static readonly Dictionary<string, string> Keys = new()
    {
        ["TERMS_OF_USE"] = "legal.terms", ["PRIVACY_POLICY"] = "legal.privacy", ["DISCLAIMER"] = "legal.disclaimer", ["THIRD_PARTY_LICENSES"] = "legal.licenses",
        ["CREDITS"] = "legal.credits",
    };

    /// <summary>true = accepted. Declining, Esc and closing the window all mean "I do not agree".</summary>
    public static bool AskConsent(Core.LegalInfo info, bool detects)
    {
        var w = DialogKit.Make(Core.AppInfo.Name, 520);
        w.ShowInTaskbar = true; // the first window of the app: it must be findable
        var yes = DialogKit.Button(Loc.T("consent.accept"), primary: true);
        var no = DialogKit.Button(Loc.T("consent.decline"));
        yes.Click += (_, _) => w.DialogResult = true;
        no.Click += (_, _) => w.DialogResult = false;
        no.IsCancel = true;
        System.Windows.Automation.AutomationProperties.SetAutomationId(yes, "ConsentAccept");
        System.Windows.Automation.AutomationProperties.SetAutomationId(no, "ConsentDecline");
        var title = DialogKit.Text(Loc.T("consent.title"));
        title.SetResourceReference(TextBlock.FontSizeProperty, "FsTitle"); title.FontWeight = FontWeights.Bold;
        w.Content = new StackPanel
        {
            Margin = new Thickness(16, 14, 16, 16),
            Children = { title, DialogKit.Text(Loc.T("consent.body")), Links(w), DialogKit.Text(Loc.F("consent.note", info.TermsVersion, info.EffectiveDate), true), DialogKit.Buttons(no, yes) },
        };
        if (detects) ((StackPanel)w.Content).Children.Insert(2, DialogKit.Text(Loc.T("consent.clipboard"))); // not after an update where it is still off: that is asked by itself
        return w.ShowDialog() == true;
    }

    /// <summary>Asked once after an update: may the app look at what is copied? No answer is preselected; Esc and closing mean no.</summary>
    public static bool AskDetect(Window owner)
    {
        var w = DialogKit.Make(Core.AppInfo.Name, 520);
        w.Owner = owner;
        var yes = DialogKit.Button(Loc.T("ask.detect.yes"), primary: true);
        var no = DialogKit.Button(Loc.T("ask.detect.no"));
        yes.Click += (_, _) => w.DialogResult = true;
        no.IsCancel = true;
        System.Windows.Automation.AutomationProperties.SetAutomationId(yes, "DetectYes");
        System.Windows.Automation.AutomationProperties.SetAutomationId(no, "DetectNo");
        var title = DialogKit.Text(Loc.T("ask.detect.title"));
        title.SetResourceReference(TextBlock.FontSizeProperty, "FsTitle"); title.FontWeight = FontWeights.Bold;
        w.Content = new StackPanel
        {
            Margin = new Thickness(16, 14, 16, 16),
            Children = { title, DialogKit.Text(Loc.T("ask.detect.body")), DialogKit.Text(Loc.T("ask.detect.privacy")), DialogKit.Text(Loc.T("ask.detect.note"), true), DialogKit.Buttons(no, yes) },
        };
        return w.ShowDialog() == true;
    }

    /// <summary>The documents to accept as link buttons (consent dialog and Settings use the same names); Credits is informational, so only Settings lists it.</summary>
    private static WrapPanel Links(Window owner)
    {
        var p = new WrapPanel { Margin = new Thickness(-6, 0, 0, 12) };
        foreach (var (doc, key) in Keys.Where(k => k.Key != "CREDITS"))
        {
            var b = new Button { Content = Loc.T(key), Style = (Style)Application.Current.FindResource("LinkButton"), Margin = new Thickness(0, 0, 8, 4) };
            System.Windows.Automation.AutomationProperties.SetAutomationId(b, "Legal_" + doc);
            b.Click += (_, _) => Show(doc, owner);
            p.Children.Add(b);
        }
        return p;
    }

    public static void Show(string doc, Window? owner = null)
    {
        var w = DialogKit.Make(Loc.T(Keys[doc]), 720);
        if (owner is not null) w.Owner = owner;
        w.SizeToContent = SizeToContent.Manual;
        w.Height = Math.Min(680, SystemParameters.WorkArea.Height - 40);
        w.ResizeMode = ResizeMode.CanResize;
        w.MinWidth = 360; w.MinHeight = 300;
        var close = DialogKit.Button(Loc.T("ui.close"), primary: true);
        close.IsCancel = close.IsDefault = true;
        close.Click += (_, _) => w.Close();
        System.Windows.Automation.AutomationProperties.SetAutomationId(close, "LegalClose");
        var buttons = DialogKit.Buttons(close);
        buttons.Margin = new Thickness(16, 8, 16, 14);
        DockPanel.SetDock(buttons, Dock.Bottom);
        var file = Core.Legal.DocumentPath(Core.Legal.Folder, Loc.Language, doc);
        string text;
        try { text = File.ReadAllText(file); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { text = Loc.T("legal.missing"); }
        var body = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Padding = new Thickness(18, 14, 18, 0), Content = Render(text), Focusable = true };
        System.Windows.Automation.AutomationProperties.SetAutomationId(body, "LegalText");
        w.Content = new DockPanel { Children = { buttons, body } };
        w.ShowDialog();
    }

    /// <summary>
    /// The small Markdown subset the legal files use: #, ## and ### headings, "- " bullets, **bold**, &lt;https://...&gt; and plain lines.
    /// shortcut: no tables, links or nesting; keep the legal files to that subset (the gate test checks no table rows).
    /// </summary>
    public static StackPanel Render(string markdown)
    {
        var panel = new StackPanel();
        foreach (var raw in markdown.Replace("\r", "").Split('\n'))
        {
            var line = raw.TrimEnd();
            if (line.Length == 0) continue;
            var level = line.StartsWith("### ", StringComparison.Ordinal) ? 3 : line.StartsWith("## ", StringComparison.Ordinal) ? 2 : line.StartsWith("# ", StringComparison.Ordinal) ? 1 : 0;
            var bullet = level == 0 && line.StartsWith("- ", StringComparison.Ordinal);
            var text = level > 0 ? line[(level + 1)..] : bullet ? line[2..] : line;
            text = System.Text.RegularExpressions.Regex.Replace(text, @"<(https?://[^\s>]+)>", "$1"); // CREDITS.md writes URLs as <https://...>; shown as plain text
            var t = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                FontSize = level switch { 1 => 20, 2 => 16, _ => 14 } + (Loc.IsRtl ? 1 : 0),
                FontWeight = level > 0 ? FontWeights.Bold : FontWeights.Normal,
                Margin = level switch { 1 => new Thickness(0, 0, 0, 8), 2 => new Thickness(0, 14, 0, 6), 3 => new Thickness(0, 10, 0, 4), _ => bullet ? new Thickness(14, 0, 0, 6) : new Thickness(0, 0, 0, 8) },
            };
            if (bullet) t.Inlines.Add(new System.Windows.Documents.Run("•  "));
            var parts = text.Split("**");
            for (var i = 0; i < parts.Length; i++)
                if (parts[i].Length > 0) t.Inlines.Add(new System.Windows.Documents.Run(parts[i]) { FontWeight = i % 2 == 1 ? FontWeights.SemiBold : t.FontWeight });
            panel.Children.Add(t);
        }
        return panel;
    }
}
