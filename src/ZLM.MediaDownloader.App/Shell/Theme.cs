using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace ZLM.MediaDownloader.App;

/// <summary>
/// Design (Aurora, Mica, Studio) × light/dark. Writes one set of colour tokens into the app's resources, so the
/// active design, the settings sheet and every dialog repaint at once; the window then swaps in the design's view.
/// Palettes: docs/design/redesign/tokens.*.json (every text pair passes WCAG AA).
/// </summary>
public static class Theme
{
    public static bool IsDark { get; private set; }
    public static string Design { get; private set; } = "aurora";
    public static event Action? Changed;

    private static ResourceDictionary? _tokens;
    private const string FluentPack = "pack://application:,,,/PresentationFramework.Fluent;component/Themes/";

    // bg, surface, surface2, border, input, text, muted, accent, accent2, onAccent, success, danger, glass, glassEdge, glassHi, shade
    private static readonly Dictionary<(string, bool), string[]> Palettes = new()
    {
        [("aurora", true)] = ["#061A1D", "#0F2A2E", "#163539", "#24474C", "#5E8A90", "#EAF6F7", "#93B3B7", "#19A9B6", "#5FE0EA", "#021417", "#62D6A0", "#FF8F85", "#940F2A2E", "#1AFFFFFF", "#29FFFFFF", "#73000000"],
        [("aurora", false)] = ["#E9F2F3", "#FFFFFF", "#F1F7F8", "#C9DCDF", "#6F8F94", "#0B2528", "#46646A", "#0A6873", "#19A9B6", "#FFFFFF", "#1F7A4D", "#B42318", "#A8FFFFFF", "#1F0A3C42", "#E6FFFFFF", "#290A282D"],
        [("mica", true)] = ["#1B1E23", "#262A30", "#2E333A", "#3A3F47", "#7D8691", "#F2F4F6", "#A9B1BB", "#2CC0CC", "#2CC0CC", "#04252A", "#6FD39B", "#FF8A80", "#D9262A30", "#3A3F47", "#14FFFFFF", "#59000000"],
        [("mica", false)] = ["#F3F4F6", "#FFFFFF", "#F6F7F9", "#DDE1E6", "#8A939D", "#16191D", "#59626C", "#0A6873", "#19A9B6", "#FFFFFF", "#1F7A4D", "#B42318", "#E6FFFFFF", "#DDE1E6", "#FFFFFFFF", "#14141E28"],
        [("studio", true)] = ["#0E1112", "#171B1D", "#1F2427", "#2B3134", "#737D82", "#F1F3F4", "#A3ACB0", "#3CC6D1", "#12383C", "#03191C", "#6FD39B", "#FF8A80", "#171B1D", "#2B3134", "#0FFFFFFF", "#59000000"],
        [("studio", false)] = ["#F6F7F7", "#FFFFFF", "#EEF1F1", "#E3E6E7", "#858E92", "#101416", "#5C656A", "#0A6873", "#DCEEEF", "#FFFFFF", "#1F7A4D", "#B42318", "#FFFFFF", "#E3E6E7", "#FFFFFFFF", "#12101416"],
    };
    private static readonly string[] Keys =
        ["Bg", "Surface", "Surface2", "BorderBrush", "InputBorder", "Text", "Muted", "Accent", "Accent2", "OnAccent", "Success", "Danger", "Glass", "GlassEdge", "GlassHi", "Shade"];

    /// <summary>Mica needs Windows 11 22H2 or later; before that the Mica design paints a plain background.</summary>
    public static bool MicaSupported => Environment.OSVersion.Version.Build >= 22621;

    /// <param name="settings">Only for the first-run consent, which runs before <see cref="Services.Init"/>.</param>
    public static void Apply(Core.AppSettings? settings = null)
    {
        var s = settings ?? Services.S;
        IsDark = s.Theme switch { "dark" => true, "light" => false, _ => SystemIsDark() };
        Design = Palettes.ContainsKey((s.Design, true)) ? s.Design : "aurora";
        var p = Palettes[(Design, IsDark)];
        var r = new ResourceDictionary();
        for (var i = 0; i < Keys.Length; i++) r[Keys[i]] = Frozen(C(p[i]));
        r["ShadeColor"] = C(p[15]);
        r["Warning"] = Frozen(C(IsDark ? "#F2BE55" : "#8A5A00"));
        // ZLM site pictograms (Shell/SiteIcon.cs): own colours, not the sites' brand colours; 4.4:1 or better on every surface (docs/design/icons)
        foreach (var (site, light, dark) in new[] { ("youtube", "#1F68A8", "#82BDF2"), ("tiktok", "#6446C8", "#B9A6FF"), ("facebook", "#1B7350", "#72D7A9"), ("instagram", "#8F5300", "#F2BF63") })
        {
            var ink = C(IsDark ? dark : light);
            r[$"Site.{site}.Ink"] = Frozen(ink);
            r[$"Site.{site}.Tile"] = Frozen(Color.FromArgb((byte)(IsDark ? 43 : 28), ink.R, ink.G, ink.B));
        }
        r["Glow"] = IsDark ? 0.6 : 0.42; // Aurora: how strongly the video's colours light the window
        // the window itself: Mica shows through only in the Mica design
        r["WindowFill"] = Design == "mica" && MicaSupported ? Brushes.Transparent : r["Bg"];
        r["UiFont"] = Application.Current.FindResource(Design switch { "aurora" => "ReadexFont", "studio" => "PlexFont", _ => "SegoeFont" });
        ApplyAccent(r, C(p[7]), C(p[9]));
        var dicts = Application.Current.Resources.MergedDictionaries;
        var at = _tokens is null ? -1 : dicts.IndexOf(_tokens);
        if (at >= 0) dicts[at] = r; else dicts.Insert(1, r);
        _tokens = r;
        // WPF Fluent styles for the few stock controls (combo boxes, text boxes, scroll bars)
        var fi = dicts.ToList().FindIndex(d => d.Source?.OriginalString.Contains("PresentationFramework.Fluent", StringComparison.OrdinalIgnoreCase) == true);
        var fluent = new ResourceDictionary { Source = new Uri(FluentPack + (IsDark ? "Fluent.Dark.xaml" : "Fluent.Light.xaml"), UriKind.Absolute) };
        if (fi >= 0) dicts[fi] = fluent; else dicts.Insert(0, fluent);
        foreach (Window w in Application.Current.Windows) ApplyTitleBar(w);
        Changed?.Invoke();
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

    /// <summary>Dark or light caption buttons (DWMWA_USE_IMMERSIVE_DARK_MODE), and the Mica backdrop for the Mica design.</summary>
    public static void ApplyTitleBar(Window w)
    {
        var h = new System.Windows.Interop.WindowInteropHelper(w).Handle;
        if (h == IntPtr.Zero) return;
        var dark = IsDark ? 1 : 0;
        _ = DwmSetWindowAttribute(h, 20, ref dark, sizeof(int));
        if (!MicaSupported) return;
        var backdrop = w is MainWindow && Design == "mica" ? 2 : 1; // DWMWA_SYSTEMBACKDROP_TYPE: 2 = Mica, 1 = none
        _ = DwmSetWindowAttribute(h, 38, ref backdrop, sizeof(int));
    }

    private static bool SystemIsDark() =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is int v && v == 0;
}
