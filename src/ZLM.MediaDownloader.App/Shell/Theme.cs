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

    // The stage (design «المسرح»): the window has no colour of its own. The picture's light fills the room (Shell/Room.cs), and everything on it is
    // white or ink. "a|b" runs from a, at the top, to b. Nothing behind the window is read or blurred, so it costs nothing while it stands still.
    private static readonly (string Key, string Light, string Dark)[] Colours =
    [
        ("Surface", "#ECEEF2", "#0B0C10"), ("Menu", "#FFFFFF", "#23242D"), ("Plate", "#FAFBFD", "#1E1F27"), ("BorderBrush", "#2E141822", "#21FFFFFF"),
        ("Text", "#15171D", "#F4F4F7"), ("Muted", "#4C515D", "#B6B8C3"), ("HeadMuted", "#3F4653", "#DADBE3"),
        ("Hover", "#14141822", "#1AFFFFFF"), ("Press", "#24141822", "#0DFFFFFF"), ("Focus", "#15171D", "#FFFFFF"),
        ("Key", "#1D2029", "#ECEBF4"), ("KeyHover", "#2C303D", "#FFFFFF"), ("KeyPress", "#12141A", "#D6D5E0"), ("OnKey", "#FFFFFF", "#15151C"),
        ("Quiet", "#B8FFFFFF", "#1AFFFFFF"), ("QuietHover", "#F2FFFFFF", "#29FFFFFF"), ("QuietPress", "#80FFFFFF", "#12FFFFFF"), ("QuietRim", "#1F141822", "#33FFFFFF|#0FFFFFFF"),
        ("Well", "#1A141822", "#57000000"), ("WellRim", "#29141822|#0A141822", "#6B000000|#14FFFFFF"), ("SegOn", "#FFFFFF", "#EBFFFFFF"), ("OnSeg", "#15171D", "#15151C"),
        ("Knob", "#FFFFFF", "#C9CAD4"), ("KnobOn", "#FFFFFF", "#15151C"),
        ("Accent", "#1D2029", "#ECEBF4"), ("Ok", "#07593A", "#8FE3B4"), ("Bad", "#C02A37", "#CA3843"), ("Danger", "#A3202C", "#FF9A9A"),
        ("Unlit", "#29141822", "#6B000000"), ("Scrim", "#B30A0B10", "#B30A0B10"), ("ScrimHover", "#DB0A0B10", "#DB0A0B10"), ("Over", "#99050609", "#99050609"),
    ];
    // the keys WPF Fluent's stock controls read, which would otherwise be Windows' neutral grays
    private static readonly (string Key, string From)[] Stock =
    [
        ("ToolTipBackground", "Menu"), ("ToolTipBackgroundBrush", "Menu"), ("ToolTipForeground", "Text"), ("ToolTipForegroundBrush", "Text"), ("ToolTipBorderBrush", "BorderBrush"),
        ("ContextMenuBackground", "Menu"), ("ContextMenuForeground", "Text"), ("ContextMenuBorderBrush", "BorderBrush"),
    ];
    // ZLM-SHARED-1 §1.3: Arabic letters are drawn a little larger. Latin-only values (numbers, names) keep their fixed sizes in the XAML.
    private static readonly (string Key, double En, double Ar)[] Sizes = [("FsBody", 13.5, 14), ("FsNote", 12.5, 13), ("FsTag", 12, 12.5), ("FsKey", 12.5, 13.5), ("FsTitle", 18, 19), ("FsHead", 17.5, 18.5),
        ("LhBody", 20.5, 21), ("LhText", 23.5, 24.5), ("LhNote", 20, 21), ("LhTitle", 26, 27.5), ("LhHead", 25.5, 27)];

    /// <param name="settings">Only for the first-run consent, which runs before <see cref="Services.Init"/>.</param>
    public static void Apply(Core.AppSettings? settings = null)
    {
        IsDark = (settings ?? Services.S).Theme switch { "dark" => true, "light" => false, _ => SystemIsDark() };
        var r = new ResourceDictionary();
        foreach (var (key, light, dark) in Colours)
            r[key] = (IsDark ? dark : light).Split('|') is [var top, var foot] ? Gradient(new Point(0, 1), (C(top), 0), (C(foot), 1)) : Frozen(C(IsDark ? dark : light));
        // the light that lies over the picture's own, so that words stay readable on any picture
        r["Veil"] = IsDark ? Gradient(new Point(0, 1), (C("#6B090A0E"), 0), (C("#94090A0E"), 0.55), (C("#CC090A0E"), 1))
            : Gradient(new Point(0, 1), (C("#BDF0F2F6"), 0), (C("#B3F0F2F6"), 0.3), (C("#C2F0F2F6"), 0.55), (C("#E6F2F4F8"), 1));
        // without a picture: the four colours of the app's icon, from under the floor
        r["OwnGround"] = Frozen(C(IsDark ? "#101220" : "#EEF0F6"));
        r["OwnBlue"] = Glow(C(IsDark ? "#D9485CE8" : "#995F7CFF"), new Point(0.5, 1.12), 0.9 * 0.72, 1.1 * 0.72);
        r["OwnTeal"] = Glow(C(IsDark ? "#D90FA492" : "#B33BD9BC"), new Point(0.84, 1.08), 0.44, 0.62);
        r["OwnAmber"] = Glow(C(IsDark ? "#CCF78F1E" : "#BFFFC04F"), new Point(0.16, 1.08), 0.44, 0.62);
        r["OwnCoral"] = Glow(C(IsDark ? "#D9F0405F" : "#B3FF7D72"), new Point(0.5, 1.06), 0.46, 0.52);
        r["OwnVeil"] = IsDark ? Gradient(new Point(0, 1), (C("#99090A0E"), 0), (C("#57090A0E"), 0.7), (C("#1F090A0E"), 1)) : Gradient(new Point(0, 1), (C("#80FFFFFF"), 0), (C("#26FFFFFF"), 1));
        Color sheet = C(IsDark ? "#B80E0F16" : "#C7F6F7FA");
        var paper = new LinearGradientBrush(sheet with { A = 0 }, sheet, default, new Point(0, 40)) { MappingMode = BrushMappingMode.Absolute };
        paper.Freeze();
        r["Sheet"] = paper;
        var lit = ((SolidColorBrush)r["Key"]).Color;
        r["RunLight"] = Gradient(new Point(1, 0), (lit with { A = 0 }, 0.25), (lit, 0.5), (lit with { A = 0 }, 0.75));
        r["ShadowOpacity"] = IsDark ? 1.0 : 0.5;
        r["IsDark"] = IsDark;
        // a colour of its own, because text under an opacity is drawn without ClearType
        r["OnKeySoft"] = Frozen(((SolidColorBrush)r["OnKey"]).Color with { A = 0xC7 });
        foreach (var (key, from) in Stock) r[key] = r[from];
        foreach (var (key, en, ar) in Sizes) r[key] = Localization.Loc.IsRtl ? ar : en;
        ApplyAccent(r, ((SolidColorBrush)r["Accent"]).Color, ((SolidColorBrush)r["OnKey"]).Color);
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
    private static LinearGradientBrush Gradient(Point to, params (Color Colour, double At)[] stops)
    {
        var b = new LinearGradientBrush(new GradientStopCollection(stops.Select(s => new GradientStop(s.Colour, s.At))), default, to);
        b.Freeze();
        return b;
    }
    private static RadialGradientBrush Glow(Color light, Point at, double width, double height)
    {
        var b = new RadialGradientBrush(light, light with { A = 0 }) { Center = at, GradientOrigin = at, RadiusX = width, RadiusY = height };
        b.Freeze();
        return b;
    }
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

    /// <summary>Dark or light caption buttons (DWMWA_USE_IMMERSIVE_DARK_MODE); a dialog's title bar in the colours of the main window's head (Windows 11, ignored before).</summary>
    public static void ApplyTitleBar(Window w)
    {
        var h = new System.Windows.Interop.WindowInteropHelper(w).Handle;
        if (h == IntPtr.Zero) return;
        var dark = IsDark ? 1 : 0;
        _ = DwmSetWindowAttribute(h, 20, ref dark, sizeof(int));
        if (System.Windows.Shell.WindowChrome.GetWindowChrome(w) is not null) return; // the main window draws its own
        int head = Bgr("Surface"), text = Bgr("Text");
        _ = DwmSetWindowAttribute(h, 35, ref head, sizeof(int));
        _ = DwmSetWindowAttribute(h, 36, ref text, sizeof(int));

        static int Bgr(string key) => ((SolidColorBrush)Application.Current.Resources[key]).Color is var c ? c.R | c.G << 8 | c.B << 16 : 0;
    }

    /// <summary>
    /// ZLM-EXC-MD-002: text as Windows draws it (ClearType when it is on there). The hint is needed because the window's glass frame makes
    /// WPF take its ground for transparent. On an upright screen the colour stripes lie the other way, so there it is grayscale.
    /// </summary>
    public static void Smooth(Window w)
    {
        var upright = WindowPlace.WorkArea(w) is var area && area.Height > area.Width;
        RenderOptions.SetClearTypeHint(w, ClearTypeHint.Enabled);
        TextOptions.SetTextRenderingMode(w, upright ? TextRenderingMode.Grayscale : TextRenderingMode.Auto);
    }

    /// <summary>Windows' own look was switched while the app runs.</summary>
    public static void Follow() { if (Services.S.Theme is not ("dark" or "light") && SystemIsDark() != IsDark) Apply(); }

    /// <summary>
    /// Native menus (the notification icon's) in the app's look. Windows offers this only by number in uxtheme.dll (SetPreferredAppMode,
    /// FlushMenuThemes; Windows 10 1903 and later); where it is missing the menu stays as Windows draws it.
    /// </summary>
    public static void ApplyToMenus()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 18362)) return;
        try { _ = SetPreferredAppMode(IsDark ? 2 : 3); FlushMenuThemes(); }
        catch (EntryPointNotFoundException) { }
    }

    [DllImport("uxtheme.dll", EntryPoint = "#135")] private static extern int SetPreferredAppMode(int mode);
    [DllImport("uxtheme.dll", EntryPoint = "#136")] private static extern void FlushMenuThemes();

    private static bool SystemIsDark() =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is int v && v == 0;
}
