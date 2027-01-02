using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App.Views;

/// <summary>The app's questions: a plate over the dimmed window with its name, its words and its keys side by side (Themes/Styles.xaml, Dialog).</summary>
public static class DialogKit
{
    private const double Shadow = 28; // the transparent margin of the template

    /// <param name="words">What stands between the name and the keys.</param>
    public static Window Make(string title, IEnumerable<UIElement> words, params Button[] keys)
    {
        var body = new StackPanel();
        foreach (var x in words) body.Children.Add(x);
        var head = Styled("Head", title);
        head.SetResourceReference(TextBlock.FontSizeProperty, "FsHead");
        head.SetResourceReference(TextBlock.LineHeightProperty, "LhHead");
        head.Margin = new Thickness(0, 0, 0, body.Children.Count > 0 ? 6 : 0);
        var row = new KeyRow { Margin = new Thickness(0, 16, 0, 0) };
        foreach (var k in keys) row.Children.Add(k);
        DockPanel.SetDock(head, Dock.Top);
        DockPanel.SetDock(row, Dock.Bottom);
        var w = new Window
        {
            Title = title, Width = 464 + 2 * Shadow, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, WindowStyle = WindowStyle.None, AllowsTransparency = true,
            UseLayoutRounding = true, FlowDirection = LocSource.Instance.FlowDirection, ShowInTaskbar = false, Style = (Style)Application.Current.FindResource("Dialog"),
            Content = new DockPanel { Margin = new Thickness(24), Children = { head, row, new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Content = body } } },
        };
        w.SetResourceReference(Window.ForegroundProperty, "Text");
        w.SetResourceReference(Window.FontFamilyProperty, "UiFont");
        w.SetResourceReference(Window.FontSizeProperty, "FsBody");
        if (Application.Current.MainWindow is { IsVisible: true } owner && owner != w) w.Owner = owner;
        w.WindowStartupLocation = w.Owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        w.MaxHeight = WindowPlace.WorkArea(w.Owner ?? w).Height; // the words scroll on a small screen; the keys stay
        w.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) w.DragMove(); };
        w.Loaded += (_, _) => WindowPlace.MoveUpInto(w, w.ActualHeight);
        return w;
    }

    /// <summary>Over the dimmed main window. True = the key that agrees was pressed.</summary>
    public static bool Show(Window w)
    {
        var main = w.Owner as MainWindow;
        main?.Dim(1);
        try { return w.ShowDialog() == true; }
        finally { main?.Dim(-1); }
    }

    private static TextBlock Styled(string style, string s) => new() { Text = s, Style = (Style)Application.Current.FindResource(style) };

    public static TextBlock Text(string s, bool muted = false)
    {
        var t = muted ? Styled("MutedText", s) : new TextBlock { Text = s, TextWrapping = TextWrapping.Wrap };
        t.Margin = new Thickness(0, 4, 0, 4);
        if (!muted) t.SetResourceReference(TextBlock.LineHeightProperty, "LhText");
        return t;
    }

    /// <summary>The key that agrees: it closes the dialog with true.</summary>
    public static Button Yes(string text, string id, bool bad = false)
    {
        var b = Key(text, id, bad ? "BadButton" : "PrimaryButton");
        b.IsDefault = !bad;
        b.Click += (_, _) => Window.GetWindow(b)!.DialogResult = true;
        return b;
    }

    /// <summary>The key that changes nothing; Esc and Alt+F4 mean the same. <paramref name="safe"/>: Enter too.</summary>
    public static Button No(string text, string id, bool safe = false)
    {
        var b = Key(text, id, "Btn");
        b.IsCancel = true;
        b.IsDefault = safe;
        return b;
    }

    private static Button Key(string text, string id, string style)
    {
        var b = new Button { Content = text, Style = (Style)Application.Current.FindResource(style), MinHeight = 42, MinWidth = 96 };
        Look.SetCorner(b, new CornerRadius(12));
        AutomationProperties.SetAutomationId(b, id);
        return b;
    }
}

/// <summary>Explicit, per-download consent before yt-dlp may read a browser's cookies. ZLM never stores them.</summary>
public static class CookiesDialog
{
    public static readonly string[] Browsers = ["firefox", "chrome", "edge", "brave", "opera", "vivaldi", "chromium"];

    public static string? Ask()
    {
        var combo = new ComboBox { ItemsSource = Browsers.Select(b => new ViewModels.Choice<string>("", b, char.ToUpperInvariant(b[0]) + b[1..])).ToArray(), SelectedIndex = 0, Style = (Style)Application.Current.FindResource("Select"), MinWidth = 170 };
        AutomationProperties.SetAutomationId(combo, "CookiesBrowser");
        AutomationProperties.SetName(combo, Loc.T("cookies.browser"));
        DockPanel.SetDock(combo, Dock.Right);
        var name = DialogKit.Text(Loc.T("cookies.browser"));
        name.VerticalAlignment = VerticalAlignment.Center;
        var w = DialogKit.Make(Loc.T("cookies.title"),
            [DialogKit.Text(Loc.T("cookies.body")), new DockPanel { MinHeight = 44, Children = { combo, name } }, DialogKit.Text(Loc.T("cookies.note"), true)],
            DialogKit.Yes(Loc.T("cookies.allow"), "CookiesAllow"), DialogKit.No(Loc.T("common.cancel"), "CookiesCancel"));
        return DialogKit.Show(w) ? ((ViewModels.Choice<string>)combo.SelectedItem).Value : null;
    }
}

/// <summary>The app's own update on its way: how far it is, and the way out of it.</summary>
public static class UpdateDialog
{
    /// <summary>The checked installer; null = the user cancelled, or gave up after a failure.</summary>
    public static string? Download(Core.AppRelease rel)
    {
        while (true)
        {
            var (file, error) = Run(rel);
            if (error is null) return file;
            FileLog.Error("Update not downloaded", error);
            if (!DialogKit.Show(DialogKit.Make(Loc.F("upd.failed", error.Message), [], DialogKit.Yes(Loc.T("ui.retry"), "UpdateRetry"), DialogKit.No(Loc.T("ui.close"), "UpdateClose")))) return null;
        }
    }

    private static (string? File, Exception? Error) Run(Core.AppRelease rel)
    {
        using var stop = new CancellationTokenSource();
        var bar = new ProgressBar { Maximum = 1, Height = 8, Margin = new Thickness(0, 10, 0, 8), Style = (Style)Application.Current.FindResource("Bar") };
        var figure = DialogKit.Text(" ", true);
        var w = DialogKit.Make(Loc.T("upd.downloading"), [bar, figure], DialogKit.No(Loc.T("common.cancel"), "UpdateCancel"));
        string? file = null;
        Exception? error = null;
        w.Loaded += async (_, _) =>
        {
            try
            {
                file = await Services.Updates.DownloadAsync(rel, Path.Combine(Services.Paths.Temp, "updates"),
                    new Progress<double>(p => { bar.Value = p; figure.Text = Loc.F("ui.of", Fmt.Size((long)(p * rel.Size)), Fmt.Size(rel.Size)); }), stop.Token);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { return; }
            catch (Exception e) when (e is System.Net.Http.HttpRequestException or InvalidDataException or IOException or OperationCanceledException or UnauthorizedAccessException) { error = e; }
            w.Close();
        };
        DialogKit.Show(w);
        stop.Cancel();
        return (file, error);
    }
}

/// <summary>ZLM-LEGAL-1: the first-run consent and an offline viewer for the files in legal\ next to the app.</summary>
public static class LegalDialogs
{
    public static readonly (string Doc, string Key)[] Docs =
        [("TERMS_OF_USE", "legal.terms"), ("PRIVACY_POLICY", "legal.privacy"), ("DISCLAIMER", "legal.disclaimer"), ("THIRD_PARTY_LICENSES", "legal.licenses"), ("CREDITS", "legal.credits")];

    /// <summary>true = accepted. Declining, Esc and closing the window all mean "I do not agree".</summary>
    public static bool AskConsent(Core.LegalInfo info, bool detects)
    {
        var links = new WrapPanel { Margin = new Thickness(0, 6, -8, -2) };
        List<UIElement> words = [DialogKit.Text(Loc.T("consent.body")), links, DialogKit.Text(Loc.F("consent.note", info.TermsVersion, info.EffectiveDate), true)];
        if (detects) words.Insert(1, DialogKit.Text(Loc.T("consent.clipboard"))); // not after an update where it is still off: that is asked by itself
        var yes = DialogKit.Yes(Loc.T("consent.accept"), "ConsentAccept");
        yes.IsDefault = false; // agreeing is a click or the space bar, never a stray Enter
        var w = DialogKit.Make(Loc.T("consent.title"), words, yes, DialogKit.No(Loc.T("consent.decline"), "ConsentDecline"));
        w.Title = Core.AppInfo.Name;
        w.ShowInTaskbar = true; // the first window of the app: it must be findable
        foreach (var (doc, key) in Docs.Take(3)) // the documents to accept
        {
            var b = new Button { Content = Loc.T(key), Style = (Style)Application.Current.FindResource("Btn"), Margin = new Thickness(0, 0, 8, 8) };
            AutomationProperties.SetAutomationId(b, "Legal_" + doc);
            b.Click += (_, _) => Show(doc, w);
            links.Children.Add(b);
        }
        return DialogKit.Show(w);
    }

    /// <summary>Asked once after an update: may the app look at what is copied? Esc and closing mean no.</summary>
    public static bool AskDetect(Window owner)
    {
        var yes = DialogKit.Yes(Loc.T("ask.detect.yes"), "DetectYes");
        yes.IsDefault = false; // no answer is preselected
        var w = DialogKit.Make(Loc.T("ask.detect.title"), [DialogKit.Text(Loc.T("ask.detect.body")), DialogKit.Text(Loc.T("ask.detect.privacy")), DialogKit.Text(Loc.T("ask.detect.note"), true)], yes, DialogKit.No(Loc.T("ask.detect.no"), "DetectNo"));
        w.Owner = owner;
        return DialogKit.Show(w);
    }

    public static void Show(string doc, Window? owner = null)
    {
        var tabs = new WrapPanel { Margin = new Thickness(0, 2, 0, 8) };
        var paper = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(14, 12, 14, 4), Focusable = true, Height = 300 };
        AutomationProperties.SetAutomationId(paper, "LegalText");
        var well = new Border { CornerRadius = new CornerRadius(10), Child = paper };
        well.SetResourceReference(Border.BackgroundProperty, "Well");
        var ok = DialogKit.No(Loc.T("common.ok"), "LegalClose", safe: true);
        ok.Style = (Style)Application.Current.FindResource("PrimaryButton");
        var w = DialogKit.Make(Loc.T(Docs.First(d => d.Doc == doc).Key), [tabs, well], ok);
        if (owner is not null) { w.Owner = owner; w.WindowStartupLocation = WindowStartupLocation.CenterOwner; }
        foreach (var (d, key) in Docs)
        {
            var t = new RadioButton { Content = Loc.T(key), Style = (Style)Application.Current.FindResource("Tab") };
            AutomationProperties.SetAutomationId(t, "Tab_" + d);
            t.Checked += (_, _) => { Head(w).Text = w.Title = Loc.T(key); paper.Content = Render(Read(d)); paper.ScrollToTop(); };
            tabs.Children.Add(t);
            if (d == doc) t.IsChecked = true;
        }
        DialogKit.Show(w);
    }

    private static TextBlock Head(Window w) => (TextBlock)((DockPanel)w.Content).Children[0];

    private static string Read(string doc)
    {
        try { return File.ReadAllText(Core.Legal.DocumentPath(Core.Legal.Folder, Loc.Language, doc)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return Loc.T("legal.missing"); }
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
                FontSize = level switch { 1 => 16, 2 => 14.5, _ => 13.5 } + (Loc.IsRtl ? 0.5 : 0), LineHeight = level == 1 ? 26 : 23.5,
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
