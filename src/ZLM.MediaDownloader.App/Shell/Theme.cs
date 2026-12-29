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

    // One petrol hue and its neutrals; coral only for a failure. Petrol is on the main key, the progress and the accents, in both looks.
    // "a|b" runs from a, at the top, to b. The glass is painted: light that falls on a petrol ground, and panels that let it through.
    // Nothing behind the window is read or blurred, so it costs nothing while it stands still.
    private static readonly (string Key, string Light, string Dark)[] Colours =
    [
        ("GroundLight", "#EEF5F6|#DCE8EA", "#1A272C|#0A1114"), ("GlowA", "#387CCBD3", "#2E3A9AA6"), ("GlowB", "#2E4FB3BD", "#331F7A86"),
        ("Glass", "#CCFFFFFF|#8FFFFFFF", "#15DCF3F5|#0BDCF3F5"), ("Rim", "#FFFFFFFF|#2E1D5660", "#57E6FBFC|#17E6FBFC"),
        ("Surface", "#F7FBFB", "#142024"), ("Text", "#0D2327", "#EDF4F4"), ("Muted", "#415558", "#B6C5C8"), ("BorderBrush", "#24123C44", "#21D8F0F2"),
        ("Head", "#EEF5F6", "#1A272C"), ("OnHead", "#0D2327", "#EDF4F4"), ("OnHeadMuted", "#415558", "#B6C5C8"), ("HeadHover", "#1A0C4049", "#1FFFFFFF"), ("Slot", "#E6FFFFFF|#BFFFFFFF", "#1ADCF3F5|#10DCF3F5"), ("Lip", "#64797D", "#889DA1"),
        ("Key", "#177A84|#0E535D", "#1A7F89|#0F5862"), ("KeyHover", "#197F8A|#136873", "#1B818B|#166F79"), ("KeyRim", "#80FFFFFF|#1AFFFFFF", "#8CC9F8FB|#26C9F8FB"), ("KeyBase", "#0C4049", "#0E434C"), ("OnKey", "#FFFFFF", "#FFFFFF"), ("Fill", "#177A84", "#1A7F89"),
        ("Quiet", "#120C4049|#1C0C4049", "#1CDCF3F5|#12DCF3F5"), ("QuietHover", "#200C4049|#2B0C4049", "#2EDCF3F5|#1FDCF3F5"), ("QuietRim", "#B3FFFFFF|#2E0C4049", "#4DE6FBFC|#14E6FBFC"), ("Off", "#7C9195", "#6E8286"),
        ("Accent", "#146E78", "#6ED0D9"), ("Danger", "#A5331E", "#FFAA94"),
        ("Scrim", "#A8081417", "#A8081417"), // under white signs on a picture
    ];
    // the keys WPF Fluent's stock lists, tooltips and menus read, which would otherwise be Windows' neutral grays
    private static readonly (string Key, string From)[] Stock =
    [
        ("ComboBoxDropDownBackground", "Surface"), ("ComboBoxDropDownBorderBrush", "BorderBrush"), ("ComboBoxDropDownForeground", "Text"),
        ("ComboBoxItemForeground", "Text"), ("ComboBoxItemForegroundSelected", "Text"), ("ComboBoxItemBackgroundSelected", "Quiet"),
        ("ComboBoxBackgroundPointerOver", "QuietHover"), ("ComboBoxBackgroundPressed", "QuietHover"), ("ComboBoxForegroundPointerOver", "Text"), ("ComboBoxForegroundPressed", "Text"),
        ("ToolTipBackground", "Surface"), ("ToolTipBackgroundBrush", "Surface"), ("ToolTipForeground", "Text"), ("ToolTipForegroundBrush", "Text"), ("ToolTipBorderBrush", "BorderBrush"),
        ("ContextMenuBackground", "Surface"), ("ContextMenuForeground", "Text"), ("ContextMenuBorderBrush", "BorderBrush"),
    ];
    // ZLM-SHARED-1 §1.3; Arabic letters are drawn 1 px larger. Latin-only values (numbers, names) keep their fixed sizes in the XAML.
    private static readonly (string Key, double Size)[] Sizes = [("FsCaption", 12), ("FsSmall", 13), ("FsBody", 14), ("FsTitle", 18), ("FsDisplay", 23), ("LhSmall", 20), ("LhBody", 22)];

    /// <param name="settings">Only for the first-run consent, which runs before <see cref="Services.Init"/>.</param>
    public static void Apply(Core.AppSettings? settings = null)
    {
        IsDark = (settings ?? Services.S).Theme switch { "dark" => true, "light" => false, _ => SystemIsDark() };
        var r = new ResourceDictionary();
        foreach (var (key, light, dark) in Colours)
            r[key] = (IsDark ? dark : light).Split('|') is [var top, var foot] ? Gradient(new Point(0, 1), (C(top), 0), (C(foot), 1)) : Frozen(C(IsDark ? dark : light));
        r["LightAbove"] = Glow((SolidColorBrush)r["GlowA"], new Point(0.88, 0), 0.75, 0.6);
        r["LightBelow"] = Glow((SolidColorBrush)r["GlowB"], new Point(0.06, 1), 0.8, 0.7);
        Color accent = ((SolidColorBrush)r["Accent"]).Color, none = accent with { A = 0 };
        r["ScanLight"] = Gradient(new Point(1, 0), (none, 0), (accent, 0.5), (none, 1));
        // the small tags on the keys: a colour of their own, because text under an opacity is drawn without ClearType
        foreach (var on in new[] { "Text", "OnKey" }) r[on + "Soft"] = Frozen(((SolidColorBrush)r[on]).Color with { A = 0xCC });
        foreach (var (key, from) in Stock) r[key] = r[from];
        foreach (var (key, size) in Sizes) r[key] = size + (Localization.Loc.IsRtl ? 1 : 0);
        ApplyAccent(r, ((SolidColorBrush)r["Accent"]).Color, IsDark ? C("#05191C") : Colors.White);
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
    private static RadialGradientBrush Glow(SolidColorBrush light, Point at, double width, double height)
    {
        var b = new RadialGradientBrush(light.Color, light.Color with { A = 0 }) { Center = at, GradientOrigin = at, RadiusX = width, RadiusY = height };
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
        int head = Bgr("Head"), text = Bgr("OnHead");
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
