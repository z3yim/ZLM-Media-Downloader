using System.Text.Json;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.Tests;

/// <summary>ZLM-LEGAL-1 §6: legal\ is complete for every UI language and ships in the app's build output.</summary>
public class LegalTests
{
    private static string RepoRoot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "ZLM.MediaDownloader.sln"))) d = d.Parent;
        return d?.FullName ?? throw new DirectoryNotFoundException("repository root not found");
    }

    private static string SourceLegal => Path.Combine(RepoRoot(), "legal");

    private static string AppOutputLegal()
    {
        // tests and app build with the same configuration (Debug or Release)
        var config = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
        return Path.Combine(RepoRoot(), "src", "ZLM.MediaDownloader.App", "bin", config, "net10.0-windows", "win-x64", "legal");
    }

    [Fact]
    public void LegalJson_matches_the_standard_and_lists_every_ui_language()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceLegal, "legal.json")));
        var r = doc.RootElement;
        Assert.Equal("ZLM-LEGAL-1", r.GetProperty("standard").GetString());
        Assert.Equal(AppInfo.Name, r.GetProperty("app").GetString());
        Assert.Equal("public", r.GetProperty("distribution").GetString());
        Assert.True(r.GetProperty("consent_required").GetBoolean());
        var langs = r.GetProperty("languages").EnumerateArray().Select(e => e.GetString()).ToHashSet();
        foreach (var lang in Loc.Languages) Assert.Contains(lang, langs);
        Assert.NotNull(Legal.Load(SourceLegal));
    }

    [Fact]
    public void Every_language_has_the_four_documents_in_the_subset_the_viewer_renders()
    {
        var info = Legal.Load(SourceLegal)!;
        foreach (var lang in Loc.Languages)
            foreach (var name in Legal.Documents)
            {
                var file = Path.Combine(SourceLegal, lang, name + ".md");
                Assert.True(File.Exists(file), file);
                var text = File.ReadAllText(file);
                Assert.Contains("Copyright © 2026 ZLM Software", text);
                Assert.Contains(AppInfo.Name, text);
                Assert.Contains(info.TermsVersion, text);
                Assert.DoesNotContain("{{", text);
                // the in-app viewer has no table support
                Assert.DoesNotContain(text.Split('\n'), l => l.TrimStart().StartsWith('|'));
            }
    }

    [Fact]
    public void Legal_files_are_copied_to_the_app_build_output()
    {
        var output = AppOutputLegal();
        Assert.True(File.Exists(Path.Combine(output, "legal.json")), output);
        foreach (var lang in Loc.Languages)
            foreach (var name in Legal.Documents)
            {
                var rel = Path.Combine(lang, name + ".md");
                Assert.True(File.Exists(Path.Combine(output, rel)), Path.Combine(output, rel));
                Assert.Equal(File.ReadAllBytes(Path.Combine(SourceLegal, rel)), File.ReadAllBytes(Path.Combine(output, rel)));
            }
    }

    [Theory]
    [InlineData(null, "1.0", true)]
    [InlineData("", "1.0", true)]
    [InlineData("garbage", "1.0", true)]
    [InlineData("1.0", "1.0", false)]
    [InlineData("1.0", "1.1", false)]  // minor change: not asked again
    [InlineData("1.4", "2.0", true)]   // major change: asked again
    [InlineData("2.0", "1.0", false)]
    public void Consent_is_asked_again_only_on_a_major_version(string? accepted, string current, bool expected) =>
        Assert.Equal(expected, Legal.NeedsConsent(accepted, current));

    [Fact]
    public void Old_settings_files_still_load_and_consent_fields_use_the_standard_names()
    {
        var root = Path.Combine(Path.GetTempPath(), "zlm-legal-" + Guid.NewGuid().ToString("N"));
        try
        {
            var paths = new AppPaths(root);
            File.WriteAllText(paths.Settings, """{ "Language": "ar", "Theme": "dark", "UiVersion": 2, "MaxConcurrent": 5 }""");
            var store = new SettingsStore(paths);
            var s = store.Load();
            Assert.Equal("ar", s.Language);
            Assert.Equal(5, s.MaxConcurrent);
            Assert.Null(s.LegalAcceptedVersion);
            Assert.Null(s.LegalAcceptedAt);

            var at = new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(4));
            store.Save(s with { LegalAcceptedVersion = "1.0", LegalAcceptedAt = at });
            var json = File.ReadAllText(paths.Settings);
            Assert.Contains("\"legal_accepted_version\": \"1.0\"", json);
            Assert.Contains("\"legal_accepted_at\"", json);
            Assert.Contains("\"Theme\": \"dark\"", json); // other settings untouched

            var again = SettingsStore.Read(paths.Settings);
            Assert.Equal("1.0", again.LegalAcceptedVersion);
            Assert.Equal(at, again.LegalAcceptedAt);

            store.Reset(); // the answer is kept across a settings reset
            Assert.Equal("1.0", SettingsStore.Read(paths.Settings).LegalAcceptedVersion);
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void Reading_settings_before_consent_creates_nothing()
    {
        var root = Path.Combine(Path.GetTempPath(), "zlm-legal-" + Guid.NewGuid().ToString("N"));
        Assert.Equal(Path.GetFullPath(root), AppPaths.ResolveRoot(root));
        var s = SettingsStore.Read(Path.Combine(AppPaths.ResolveRoot(root), "settings.json"));
        Assert.Null(s.LegalAcceptedVersion);
        Assert.False(Directory.Exists(root));
    }
}
