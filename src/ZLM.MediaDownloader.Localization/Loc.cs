using System.Globalization;
using System.Text.Json;

namespace ZLM.MediaDownloader.Localization;

/// <summary>UI text in Arabic and English. Plain JSON files embedded in this assembly, so the future bot can use the same text.</summary>
public static class Loc
{
    private static readonly Dictionary<string, Dictionary<string, string>> Tables = new()
    {
        ["en"] = LoadTable("en"),
        ["ar"] = LoadTable("ar"),
    };

    public static string Language { get; private set; } = "en";
    public static bool IsRtl => Language == "ar";
    public static CultureInfo Culture => CultureInfo.GetCultureInfo(Language == "ar" ? "ar-SA" : "en-US");
    public static event Action? Changed;

    public static IReadOnlyCollection<string> Languages => Tables.Keys;
    public static IReadOnlyDictionary<string, string> Table(string lang) => Tables[lang];

    /// <summary>"auto" picks Arabic when Windows' display language is Arabic.</summary>
    public static void SetLanguage(string lang)
    {
        var resolved = lang is "ar" or "en" ? lang : CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" ? "ar" : "en";
        if (resolved == Language) return;
        Language = resolved;
        Changed?.Invoke();
    }

    public static string T(string key) =>
        Tables[Language].TryGetValue(key, out var v) ? v : Tables["en"].TryGetValue(key, out var e) ? e : key;

    public static string F(string key, params object?[] args) => string.Format(Culture, T(key), args);

    private static Dictionary<string, string> LoadTable(string lang)
    {
        using var s = typeof(Loc).Assembly.GetManifestResourceStream($"ZLM.MediaDownloader.Localization.{lang}.json")
            ?? throw new InvalidOperationException($"Missing language file {lang}.json");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(s) ?? [];
    }
}

/// <summary>Numbers, sizes and times written for the current language.</summary>
public static class Fmt
{
    public static string Size(long? bytes, bool estimate = false)
    {
        if (bytes is not { } b || b < 0) return "—";
        string[] units = [Loc.T("unit.b"), Loc.T("unit.kb"), Loc.T("unit.mb"), Loc.T("unit.gb"), Loc.T("unit.tb")];
        double v = b;
        var u = 0;
        while (v >= 1024 && u < units.Length - 1) { v /= 1024; u++; }
        var s = string.Format(Loc.Culture, u == 0 ? "{0:0} {1}" : "{0:0.##} {1}", v, units[u]);
        return estimate ? "≈ " + s : s;
    }

    public static string Speed(double? bps) => bps is > 0 ? Size((long)bps) + Loc.T("unit.persec") : "";

    public static string Duration(double? seconds)
    {
        if (seconds is not > 0) return "";
        var t = TimeSpan.FromSeconds(Math.Round(seconds.Value));
        return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture) : t.ToString(@"m\:ss", CultureInfo.InvariantCulture);
    }

    /// <summary>"4 photos, 1 video" (Arabic counts two, three to ten, and more each in its own way).</summary>
    public static string Items(int photos, int videos)
    {
        static string One(string what, int n) => Loc.F($"cnt.{what}.{(n == 1 ? "1" : n == 2 ? "2" : n <= 10 ? "few" : "many")}", n);
        return videos == 0 ? One("photo", photos) : photos == 0 ? One("video", videos) : Loc.F("cnt.both", One("photo", photos), One("video", videos));
    }

    public static string Eta(int? seconds)
    {
        if (seconds is not > 0) return "";
        var t = TimeSpan.FromSeconds(seconds.Value);
        var text = t.TotalHours >= 1 ? Loc.F("eta.hm", (int)t.TotalHours, t.Minutes)
            : t.TotalMinutes >= 1 ? Loc.F("eta.ms", t.Minutes, t.Seconds) : Loc.F("eta.s", t.Seconds);
        return Loc.F("eta.left", text);
    }
}
