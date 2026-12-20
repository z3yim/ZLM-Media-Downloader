using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App.Views;

/// <summary>Explicit consent before any sign-in is made or read. ZLM never sees or keeps a password.</summary>
public static class SignInDialog
{
    /// <returns>"" = the site's own sign-in page in the app; a browser's name = that browser's sign-in, for this link only; null = neither.</returns>
    /// <param name="ownOnly">From Settings: there is no link to use another browser's sign-in for.</param>
    public static string? Ask(string site, bool ownOnly = false)
    {
        var name = Platform.ById(site).Name;
        var w = DialogKit.Make(Loc.F("ui.signin", name), 500);
        string? result = null;
        var ok = DialogKit.Button(Loc.T("signin.open"), primary: true);
        var no = DialogKit.Button(Loc.T("common.cancel"));
        var other = DialogKit.Link(Loc.T("ui.cookies"));
        ok.Click += (_, _) => { result = ""; w.DialogResult = true; };
        no.IsCancel = true;
        if (ownOnly) other.Visibility = Visibility.Collapsed;
        other.Click += (_, _) => { if (CookiesDialog.Ask() is { } b) { result = b; w.DialogResult = true; } };
        AutomationProperties.SetAutomationId(ok, "SignInOpen");
        AutomationProperties.SetAutomationId(no, "SignInCancel");
        AutomationProperties.SetAutomationId(other, "SignInBrowser");
        w.Content = new StackPanel
        {
            Margin = new Thickness(20),
            Children = { DialogKit.Text(Loc.F("signin.body", name)), DialogKit.Text(Loc.T("signin.note"), true), other, DialogKit.Buttons(no, ok) },
        };
        return w.ShowDialog() == true ? result : null;
    }
}

/// <summary>
/// The site's own sign-in page, in a browser profile that belongs to the app (<see cref="SiteSignIn"/>). It closes itself
/// once the site's sign-in cookie is there; only that cookie's name is looked at.
/// </summary>
public sealed class SignInWindow : Window
{
    private static (string Site, SignInWindow Window, Task<bool> Done)? _open;
    private readonly string _site;
    private readonly TaskCompletionSource<bool> _done = new();
    private readonly WebView2 _web = new();
    private readonly TextBlock _address = new() { TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, FlowDirection = FlowDirection.LeftToRight };
    private readonly DispatcherTimer _look = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private bool _signedIn;

    /// <summary>True when the user signed in. One window at a time.</summary>
    public static Task<bool> SignInAsync(string site)
    {
        if (_open is { } o)
        {
            o.Window.Activate();
            return o.Site == site ? o.Done : Task.FromResult(false);
        }
        var w = new SignInWindow(site);
        _open = (site, w, w._done.Task);
        w.Show();
        return w._done.Task;
    }

    private SignInWindow(string site)
    {
        _site = site;
        Title = Loc.F("ui.signin", Platform.ById(site).Name);
        Width = 560; Height = Math.Min(760, SystemParameters.WorkArea.Height - 40);
        MinWidth = 420; MinHeight = 480;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FlowDirection = LocSource.Instance.FlowDirection;
        SetResourceReference(BackgroundProperty, "Surface");
        SetResourceReference(ForegroundProperty, "Text");
        SetResourceReference(FontFamilyProperty, "UiFont");
        _address.SetResourceReference(ForegroundProperty, "Muted");
        var top = new StackPanel { Margin = new Thickness(16, 10, 16, 10), Children = { _address } };
        DockPanel.SetDock(top, Dock.Top);
        Content = new DockPanel { Children = { top, _web } };
        Loaded += async (_, _) => await StartAsync();
        _look.Tick += async (_, _) => await LookAsync();
        Closed += async (_, _) => await EndAsync();
    }

    private async Task StartAsync()
    {
        try
        {
            var options = new CoreWebView2EnvironmentOptions { IsCustomCrashReportingEnabled = true, Language = Loc.Language }; // = no crash reports to Microsoft
            var env = await CoreWebView2Environment.CreateAsync(null, SiteSignIn.Folder(_site), options);
            await _web.EnsureCoreWebView2Async(env);
            var c = _web.CoreWebView2;
            c.Settings.IsPasswordAutosaveEnabled = false; // the password goes to the site only
            c.Settings.IsGeneralAutofillEnabled = false;
            c.Settings.AreDevToolsEnabled = false;
            c.Settings.AreHostObjectsAllowed = false;
            c.Settings.IsWebMessageEnabled = false;
            c.NavigationStarting += (_, e) => e.Cancel = !e.Uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && e.Uri != "about:blank";
            c.NewWindowRequested += (_, e) => { e.Handled = true; if (e.Uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) c.Navigate(e.Uri); };
            c.DownloadStarting += (_, e) => e.Cancel = true;
            c.PermissionRequested += (_, e) => e.State = CoreWebView2PermissionState.Deny;
            c.SourceChanged += (_, _) => _address.Text = Uri.TryCreate(c.Source, UriKind.Absolute, out var u) ? "https://" + u.Host : "";
            c.Navigate(SiteSignIn.Sites[_site].Page);
            FileLog.Info($"Sign-in window opened ({_site})");
            _look.Start();
        }
        catch (Exception e) when (e is WebView2RuntimeNotFoundException or System.Runtime.InteropServices.COMException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            FileLog.Error("Sign-in window", e);
            Ui.Error(Loc.T("signin.noruntime"));
            Close();
        }
    }

    private async Task LookAsync()
    {
        if (_signedIn || _web.CoreWebView2 is not { } c) return;
        var (_, home, names) = SiteSignIn.Sites[_site];
        var cookies = await c.CookieManager.GetCookiesAsync(home);
        if (_signedIn || !names.All(n => cookies.Any(x => x.Name == n))) return;
        _signedIn = true;
        _look.Stop();
        Close();
    }

    private async Task EndAsync()
    {
        _look.Stop();
        var browser = _web.CoreWebView2 is { } c ? c.BrowserProcessId : 0;
        _web.Dispose();
        // the profile is complete, and free for the engine, once its browser process has ended
        if (browser != 0)
            try { using var p = System.Diagnostics.Process.GetProcessById((int)browser); await p.WaitForExitAsync(new CancellationTokenSource(TimeSpan.FromSeconds(10)).Token); }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or OperationCanceledException) { }
        _open = null;
        FileLog.Info($"Sign-in window closed ({_site}): {(_signedIn ? "signed in" : "not finished")}");
        if (_signedIn) SiteSignIn.SignedIn(_site);
        else if (!SiteSignIn.Has(_site)) SiteSignIn.SignOut(_site); // not finished: nothing is kept
        _done.TrySetResult(_signedIn);
    }
}
