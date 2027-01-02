using System.Collections;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ZLM.MediaDownloader.App.ViewModels;
using ZLM.MediaDownloader.App.Views;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines.YtDlp;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// The check of a finished build: <c>--build-self-test &lt;report&gt;</c> opens everything the program has, in both languages and looks,
/// far outside the screen, without a network, an engine or the user's own data. A missing file, resource or binding ends it with an error.
/// </summary>
internal static class SelfTest
{
    private const string Site = "https://www.facebook.com/example/videos/1"; // never read: no link is opened here

    public static int Run(string report)
    {
        File.Delete(report);
        void Say(string line) => File.AppendAllText(report, line + "\n");
        var data = Directory.CreateTempSubdirectory("zlm-selftest-").FullName;
        Environment.SetEnvironmentVariable("ZLM_DATA_DIR", data);
        var bindings = new Errors();
        PresentationTraceSources.Refresh();
        PresentationTraceSources.DataBindingSource.Listeners.Add(bindings);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((o, _) =>
        {
            var w = (Window)o;
            w.Left = -32000;
            if (w is not (MainWindow or Popup)) w.Dispatcher.BeginInvoke(w.Close, DispatcherPriority.ContextIdle); // a question: drawn, then closed as with Esc
        }));
        var failed = 0;
        var tops = new HashSet<double>();
        void Steady() { if (tops.Count > 1) throw new InvalidOperationException("the window moved up or down by itself: " + string.Join(", ", tops)); }
        void Room(string name, Action open)
        {
            Say("room " + name);
            try { open(); Draw(); }
            catch (Exception e) { failed++; Say("ERROR " + e.ToString().ReplaceLineEndings(" | ")); }
            foreach (var b in bindings.Take()) { failed++; Say("ERROR " + b); }
        }
        try
        {
            MainViewModel vm = null!;
            MainWindow win = null!;
            LegalInfo legal = null!;
            Room("the legal files", () =>
            {
                legal = Legal.Load(Legal.Folder) ?? throw new FileNotFoundException("legal.json");
                foreach (var lang in new[] { "en", "ar" })
                    foreach (var (doc, _) in LegalDialogs.Docs)
                        if (new FileInfo(Legal.DocumentPath(Legal.Folder, lang, doc)) is not { Exists: true, Length: > 100 }) throw new FileNotFoundException($"{lang} {doc}");
            });
            Room("services", () => { Services.Init(); Theme.Apply(); _ = Engines.Processes.JobObject.Shared; });
            Room("every resource", () => { foreach (var d in Application.Current.Resources.MergedDictionaries) foreach (DictionaryEntry e in d) _ = e.Value; });
            Room("the browser part", () =>
            {
                try { _ = Microsoft.Web.WebView2.Core.CoreWebView2Environment.GetAvailableBrowserVersionString(); }
                catch (Microsoft.Web.WebView2.Core.WebView2RuntimeNotFoundException) { } // Windows' own part is not on this PC; ours was found and asked
            });
            Room("the window", () =>
            {
                vm = new MainViewModel();
                Application.Current.MainWindow = win = new MainWindow { DataContext = vm, ShowInTaskbar = false, ShowActivated = false };
                win.LocationChanged += (_, _) => tops.Add(win.Top);
                win.Show();
                Draw();
                Steady();
            });
            Room("the same with its engines there", () =>
            {
                foreach (var f in new[] { "yt-dlp/current/yt-dlp.exe", "ffmpeg/current/ffmpeg.exe", "ffmpeg/current/ffprobe.exe", "deno/current/deno.exe" })
                {
                    var file = Path.Combine(Services.Paths.Engines, f); // empty: only looked for, never started
                    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                    File.WriteAllBytes(file, []);
                }
                vm.Engines.Busy = true;
                vm.Engines.Busy = false;
                if (vm.ShowSetup) throw new InvalidOperationException("the engines are not seen");
            });
            Room("the window minimized next to the clock, and back", () =>
            {
                Services.Save(s => s with { MinimizeToTray = true });
                win.Top = 200;
                Draw();
                win.WindowState = WindowState.Minimized;
                Draw();
                tops.Clear();
                win.Bring();
                Draw();
                tops.Add(200);
                Steady();
            });
            foreach (var (lang, theme) in new[] { ("ar", "dark"), ("en", "light"), ("ar", "light"), ("en", "dark") })
            {
                var how = $" ({lang}, {theme})";
                Room("the start" + how, () => { Loc.SetLanguage(lang); Services.Save(s => s with { Language = lang, Theme = theme }); Theme.Apply(); vm.ShowSettings = false; vm.Screen.Url = ""; });
                Room("a video" + how, () => vm.Screen.Show(Site, Media("Facebook", video: true)));
                Room("a tip" + how, () =>
                {
                    var tip = new ToolTip { Content = "@name", PlacementTarget = win, FlowDirection = FlowDirection.RightToLeft, IsOpen = true };
                    Draw();
                    var dir = tip.FlowDirection;
                    tip.IsOpen = false;
                    if (dir != FlowDirection.LeftToRight) throw new InvalidOperationException("the @ is parted from its name");
                });
                Room("a photo" + how, () => vm.Screen.Show(Site, Media("Instagram", video: false)));
                Room("a set" + how, () => vm.Screen.Show(Site, Media("Instagram", video: false) with { Items = [Media("Instagram", false), Media("Instagram", true)] }));
                Room("a failure" + how, () => { vm.Screen.ShowFailure(Site, new Failure(FailStage.Read, ErrorCode.LoginRequired, "x")); });
                Room("settings" + how, () => vm.ShowSettings = true);
                foreach (var tab in Tabs(win)) Room($"settings, {tab.Content}{how}", () => tab.IsChecked = true); // whatever sections there are
                Room("a popup" + how, () => { var p = new Popup(new PopupViewModel(Site)) { Left = -32000 }; p.Show(); Draw(); p.Vm.State = PopupState.Found; Draw(); p.Close(); });
                Room("the questions" + how, () =>
                {
                    LegalDialogs.AskConsent(legal, true);
                    LegalDialogs.AskDetect(win);
                    CookiesDialog.Ask();
                    foreach (var site in SiteSignIn.Sites.Keys) SignInDialog.Ask(site);
                    Ui.Confirm(Loc.T("ui.confirmexit"));
                    Ui.Error("x");
                });
                foreach (var (doc, _) in LegalDialogs.Docs) Room($"{doc}{how}", () => LegalDialogs.Show(doc));
            }
        }
        catch (Exception e) { failed++; Say("ERROR " + e.ToString().ReplaceLineEndings(" | ")); }
        try { Directory.Delete(data, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // in the temporary folder
        Say("NOT RUN: links, downloads, the engines and their updates, signing in, the app's own update, the icon next to the clock");
        Say(failed == 0 ? "PASSED" : $"FAILED: {failed}");
        return failed == 0 ? 0 : 1;
    }

    /// <summary>Everything that is waiting is done and drawn.</summary>
    private static void Draw() => Application.Current.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    private static RadioButton[] Tabs(DependencyObject at) =>
        [.. Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(at)).Select(i => VisualTreeHelper.GetChild(at, i))
            .SelectMany(c => c is RadioButton b && b.GroupName == "section" ? [b] : Tabs(c))];

    private static MediaInfo Media(string site, bool video) => new("1", "Test", "ZLM", null, video ? 75 : null, Site, site, false,
        video ? [new("v", "mp4", 1920, 1080, 60, "avc1", "none", 9_000_000, false, 2000, null, "SDR", null), new("a", "m4a", null, null, null, "none", "mp4a", 900_000, false, 128, null, null, null)] : [], [], [], [], null, false) { IsPhoto = !video };

    private sealed class Errors : TraceListener
    {
        private readonly List<string> _all = [];
        private string _line = "";
        public override void Write(string? message) => _line += message;
        public override void WriteLine(string? message) { _all.Add(_line + message); _line = ""; }
        public IReadOnlyList<string> Take() { var all = _all.ToArray(); _all.Clear(); return all; }
    }
}
