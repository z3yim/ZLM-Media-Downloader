using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// The app's one look, light or dark: writes one set of colour tokens and the text sizes of the current language into the
/// app's resources, so the window, the popups and every dialog repaint at once. Every text pair passes WCAG AA.
/// </summary>
public static class Theme
{
    public static bool IsDark { get; private set; }

    private static ResourceDictionary? _tokens;
    private const string FluentPack = "pack://application:,,,/PresentationFramework.Fluent;component/Themes/";

    private static readonly string[] Keys = ["Bg", "Surface", "Surface2", "BorderBrush", "InputBorder", "Text", "Muted", "Accent", "OnAccent", "Success", "Danger", "Shade"];
    private static readonly string[] Dark = ["#0D1416", "#152023", "#1E2B2F", "#293A3F", "#6F858B", "#EEF3F4", "#A2B3B7", "#58BCC3", "#05191C", "#7CD0A2", "#F59A90", "#A6060B0D"];
    private static readonly string[] Light = ["#EEF2F2", "#FFFFFF", "#E7EDED", "#D6DFE0", "#79888C", "#0F1B1E", "#53656A", "#0A6873", "#FFFFFF", "#1F7A4D", "#B42318", "#66132226"];
    // ZLM-SHARED-1 §1.3; Arabic letters are drawn 1 px larger. Latin-only values (numbers, names) keep their fixed sizes in the XAML.
    private static readonly (string Key, double Size)[] Sizes = [("FsCaption", 12), ("FsSmall", 13), ("FsBody", 14), ("FsTitle", 18), ("FsDisplay", 23), ("FsHero", 32), ("LhSmall", 20), ("LhBody", 22)];

    /// <param name="settings">Only for the first-run consent, which runs before <see cref="Services.Init"/>.</param>
    public static void Apply(Core.AppSettings? settings = null)
    {
        IsDark = (settings ?? Services.S).Theme switch { "dark" => true, "light" => false, _ => SystemIsDark() };
        var p = IsDark ? Dark : Light;
        var r = new ResourceDictionary();
        for (var i = 0; i < Keys.Length; i++) r[Keys[i]] = Frozen(C(p[i]));
        foreach (var (key, size) in Sizes) r[key] = size + (Localization.Loc.IsRtl ? 1 : 0);
        // ZLM site pictograms (Shell/SiteIcon.cs): own colours, not the sites' brand colours; 4.4:1 or better on every surface (docs/design/icons)
        foreach (var (site, light, dark) in new[] { ("youtube", "#A8432F", "#F0A08E"), ("tiktok", "#0C6C65", "#6FD0C4"), ("facebook", "#1F5FA8", "#8DBDF3"), ("instagram", "#93397E", "#E3A0D2") })
        {
            var ink = C(IsDark ? dark : light);
            r[$"Site.{site}.Ink"] = Frozen(ink);
            r[$"Site.{site}.Tile"] = Frozen(Color.FromArgb((byte)(IsDark ? 43 : 28), ink.R, ink.G, ink.B));
        }
        // quiet grounds for what is chosen or needs attention, from the same few colours
        foreach (var (key, i) in new[] { ("AccentSoft", 7), ("SuccessSoft", 9), ("DangerSoft", 10) }) r[key] = Frozen(Mix(C(p[1]), C(p[i]), IsDark || i == 7 ? 0.16 : 0.09));
        r["Chosen"] = IsDark ? r["AccentSoft"] : r["Surface"]; // the chosen part of a segmented row
        // the start screen's horizon: the four sites' colours side by side, rising from below as a download's colour does
        var horizon = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0), Opacity = IsDark ? 0.3 : 0.26 };
        foreach (var (site, at0) in new[] { ("youtube", 0.12), ("tiktok", 0.38), ("facebook", 0.62), ("instagram", 0.88) }) horizon.GradientStops.Add(new GradientStop(((SolidColorBrush)r[$"Site.{site}.Ink"]).Color, at0));
        horizon.Freeze();
        r["Horizon"] = horizon;
        // the window's ground over it, thinning towards the bottom: cheaper than an OpacityMask (60 MB on a large screen)
        var dusk = new LinearGradientBrush { StartPoint = new Point(0, 1), EndPoint = new Point(0, 0) };
        foreach (var (a, at1) in new[] { (0, 0.0), (0x8F, 0.26), (0xFF, 0.58) }) dusk.GradientStops.Add(new GradientStop(Color.FromArgb((byte)a, C(p[0]).R, C(p[0]).G, C(p[0]).B), at1));
        dusk.Freeze();
        r["Dusk"] = dusk;
        r["RoomLight"] = IsDark ? 0.26 : 0.2; // how much of the video's picture lights the window around it
        ApplyAccent(r, C(p[7]), C(p[8]));
        var dicts = Application.Current.Resources.MergedDictionaries;
        var at = _tokens is null ? -1 : dicts.IndexOf(_tokens);
        if (at >= 0) dicts[at] = r; else dicts.Insert(1, r);
        _tokens = r;
        // WPF Fluent styles for the few stock controls (combo boxes, text boxes, scroll bars)
        var fi = dicts.ToList().FindIndex(d => d.Source?.OriginalString.Contains("PresentationFramework.Fluent", StringComparison.OrdinalIgnoreCase) == true);
        var fluent = new ResourceDictionary { Source = new Uri(FluentPack + (IsDark ? "Fluent.Dark.xaml" : "Fluent.Light.xaml"), UriKind.Absolute) };
        if (fi >= 0) dicts[fi] = fluent; else dicts.Insert(0, fluent);
        foreach (Window w in Application.Current.Windows) ApplyTitleBar(w);
    }

    private static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);
    private static SolidColorBrush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
    private static Color Mix(Color a, Color b, double t) =>
        Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));

    /// <summary>Our accent into the keys WPF Fluent reads, so its stock controls use it instead of Windows' own accent.</summary>
    private static void ApplyAccent(ResourceDictionary r, Color a, Color on)
    {
        Color white = Colors.White, black = Colors.Black;
        r["AccentColor"] = a;
        r["AccentFillColorDefaultBrush"] = Frozen(a);
        r["AccentFillColorSecondaryBrush"] = Frozen(Color.FromArgb(0xE6, a.R, a.G, a.B));
        r["AccentFillColorTertiaryBrush"] = Frozen(Color.FromArgb(0xCC, a.R, a.G, a.B));
        r["AccentTextFillColorPrimaryBrush"] = Frozen(a);
        r["TextOnAccentFillColorPrimaryBrush"] = Frozen(on);
        r["SystemFillColorAttentionBrush"] = Frozen(a);
        (object Key, object BrushKey, Color Value)[] ramp =
        [
            (SystemColors.AccentColorKey, SystemColors.AccentColorBrushKey, IsDark ? Mix(a, black, 0.3) : a),
            (SystemColors.AccentColorLight1Key, SystemColors.AccentColorLight1BrushKey, IsDark ? Mix(a, black, 0.15) : Mix(a, white, 0.2)),
            (SystemColors.AccentColorLight2Key, SystemColors.AccentColorLight2BrushKey, IsDark ? a : Mix(a, white, 0.4)),
            (SystemColors.AccentColorLight3Key, SystemColors.AccentColorLight3BrushKey, Mix(a, white, IsDark ? 0.3 : 0.6)),
            (SystemColors.AccentColorDark1Key, SystemColors.AccentColorDark1BrushKey, IsDark ? Mix(a, black, 0.4) : a),
            (SystemColors.AccentColorDark2Key, SystemColors.AccentColorDark2BrushKey, Mix(a, black, IsDark ? 0.5 : 0.2)),
            (SystemColors.AccentColorDark3Key, SystemColors.AccentColorDark3BrushKey, Mix(a, black, IsDark ? 0.6 : 0.4)),
        ];
        string[] names = ["SystemAccentColor", "SystemAccentColorLight1", "SystemAccentColorLight2", "SystemAccentColorLight3", "SystemAccentColorDark1", "SystemAccentColorDark2", "SystemAccentColorDark3"];
        for (var i = 0; i < ramp.Length; i++)
        {
            r[names[i]] = ramp[i].Value;
            r[ramp[i].Key] = ramp[i].Value;
            r[ramp[i].BrushKey] = Frozen(ramp[i].Value);
        }
    }

    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    /// <summary>Dark or light caption buttons (DWMWA_USE_IMMERSIVE_DARK_MODE), and ZLM-SHARED-1's grayscale text smoothing.</summary>
    public static void ApplyTitleBar(Window w)
    {
        TextOptions.SetTextRenderingMode(w, TextRenderingMode.Grayscale);
        var h = new System.Windows.Interop.WindowInteropHelper(w).Handle;
        if (h == IntPtr.Zero) return;
        var dark = IsDark ? 1 : 0;
        _ = DwmSetWindowAttribute(h, 20, ref dark, sizeof(int));
    }

    private static bool SystemIsDark() =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is int v && v == 0;
}
