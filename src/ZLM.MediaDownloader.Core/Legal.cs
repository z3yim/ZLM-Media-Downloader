using System.Text.Json;

namespace ZLM.MediaDownloader.Core;

/// <summary>legal/legal.json (ZLM-LEGAL-1), shipped next to the app so the texts read offline.</summary>
public sealed record LegalInfo(string TermsVersion, string EffectiveDate, bool ConsentRequired);

public static class Legal
{
    public static readonly string[] Documents = ["TERMS_OF_USE", "PRIVACY_POLICY", "DISCLAIMER", "THIRD_PARTY_LICENSES", "CREDITS"];

    public static string Folder => Path.Combine(AppContext.BaseDirectory, "legal");

    /// <summary>null when legal.json is missing or unreadable.</summary>
    public static LegalInfo? Load(string folder)
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "legal.json")));
            var r = doc.RootElement;
            return new LegalInfo(r.GetProperty("terms_version").GetString()!, r.GetProperty("effective_date").GetString()!, r.GetProperty("consent_required").GetBoolean());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or KeyNotFoundException or InvalidOperationException) { return null; }
    }

    /// <summary>The document in the UI language, or English when that language has none.</summary>
    public static string DocumentPath(string folder, string language, string document)
    {
        var file = Path.Combine(folder, language, document + ".md");
        return File.Exists(file) ? file : Path.Combine(folder, "en", document + ".md");
    }

    /// <summary>Asked again only when the MAJOR number of terms_version goes up (1.x to 2.0); 1.0 to 1.1 is not asked again.</summary>
    public static bool NeedsConsent(string? accepted, string current) =>
        Major(accepted) is not { } a || Major(current) is not { } c || a < c;

    private static int? Major(string? version) =>
        version is not null && int.TryParse(version.Split('.')[0], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var m) ? m : null;
}
