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

    // One petrol hue and its neutrals; coral only for a failure. The head (title bar, link slot) is petrol in both looks.
    private static readonly (string Key, string Light, string Dark)[] Colours =
    [
        ("Head", "#0C4049", "#0E434C"), ("Slot", "#082F36", "#0A3239"), ("Lip", "#2B6770", "#2F6C76"), ("OnHead", "#EDF6F6", "#EDF6F6"), ("OnHeadMuted", "#A5C9CD", "#A5C9CD"),
        ("Pale", "#DDF1F0", "#DDF1F0"), ("OnPale", "#0A343B", "#0A343B"),
        ("Surface", "#FAFCFC", "#101719"), ("Text", "#0D2327", "#E9F0F0"), ("Muted", "#566A6E", "#97A9AC"), ("BorderBrush", "#DAE3E4", "#222F32"),
        ("Key", "#0C4049", "#11505A"), ("Quiet", "#E4ECEC", "#1A2629"), ("QuietHover", "#D7E2E2", "#223135"), ("Fill", "#177A84", "#1A7F89"),
        ("Accent", "#177A84", "#4FB3BD"), ("Danger", "#AC3721", "#FF9B82"),
    ];
    // ZLM-SHARED-1 §1.3; Arabic letters are drawn 1 px larger. Latin-only values (numbers, names) keep their fixed sizes in the XAML.
    private static readonly (string Key, double Size)[] Sizes = [("FsCaption", 12), ("FsSmall", 13), ("FsBody", 14), ("FsTitle", 18), ("FsDisplay", 23), ("LhSmall", 20), ("LhBody", 22)];

    /// <param name="settings">Only for the first-run consent, which runs before <see cref="Services.Init"/>.</param>
    public static void Apply(Core.AppSettings? settings = null)
    {
        IsDark = (settings ?? Services.S).Theme switch { "dark" => true, "light" => false, _ => SystemIsDark() };
        var r = new ResourceDictionary();
        foreach (var (key, light, dark) in Colours) r[key] = Frozen(C(IsDark ? dark : light));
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
