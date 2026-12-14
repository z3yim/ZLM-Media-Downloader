using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines;
using ZLM.MediaDownloader.Engines.Engines;
using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.Tests;

public class AdvancedTests
{
    private static readonly EngineLocations Eng = new(@"C:\e\yt-dlp.exe", @"C:\e\ffmpeg", null, null);
    private static DownloadRequest Req(AdvancedOptions o) => new() { Url = "https://example.com/v", OutputDirectory = @"D:\out", Advanced = o };
    private static string After(IReadOnlyList<string> a, string opt) => a[a.ToList().IndexOf(opt) + 1];

    [Fact]
    public void SplitArgs_groups_quotes_and_never_needs_a_shell()
    {
        Assert.Equal(["--format-sort", "res:720,codec", "--match-filter", "title ~= 'a b' & duration > 60", "x\"y"],
            YtDlpArguments.SplitArgs("--format-sort res:720,codec  --match-filter \"title ~= 'a b' & duration > 60\" x\\\"y"));
        Assert.Empty(YtDlpArguments.SplitArgs("   "));
        Assert.Equal([""], YtDlpArguments.SplitArgs("\"\""));
    }

    [Theory]
    [InlineData("--exec calc.exe")]
    [InlineData("--exec=calc.exe")]
    [InlineData("--cookies-from-browser chrome")]
    [InlineData("-P C:\\Windows")]
    [InlineData("--output C:\\x.mp4")]
    [InlineData("--update-to nightly")]
    [InlineData("--config-locations evil.conf")]
    [InlineData("--netrc-cmd whoami")]
    [InlineData("-oC:\\x.exe")]
    [InlineData("-wP C:\\Windows")]
    [InlineData("--exe calc.exe")]
    [InlineData("--alias x --exec")]
    [InlineData("--downloader C:\\evil.exe")]
    [InlineData("--ffmpeg-location C:\\evil")]
    public void Dangerous_custom_options_are_refused(string text)
    {
        Assert.NotNull(YtDlpArguments.CheckCustom(text).Refused);
        Assert.Throws<ArgumentException>(() => YtDlpArguments.ForDownload(Req(new AdvancedOptions { CustomArgs = text }), Eng));
    }

    [Fact]
    public void Advanced_options_map_to_their_flags_before_the_url()
    {
        var a = YtDlpArguments.ForDownload(Req(new AdvancedOptions
        {
            SponsorBlockRemove = "sponsor,selfpromo", SleepMin = 2, SleepMax = 5, SleepRequests = 0.5, RestrictFilenames = true, TrimFilenames = 80,
            WriteInfoJson = true, FixupPolicy = "never", SocketTimeout = 15, SplitChapters = true,
            Headers = "Referer: https://example.com/\nnot a header\nX-Token: secret123",
            ExtractorArgs = "youtube:player_client=web", CustomArgs = "--no-check-certificates --format-sort \"res:720\"",
        }), Eng);
        Assert.Equal("sponsor,selfpromo", After(a, "--sponsorblock-remove"));
        Assert.Equal("2", After(a, "--sleep-interval"));
        Assert.Equal("5", After(a, "--max-sleep-interval"));
        Assert.Equal("0.5", After(a, "--sleep-requests"));
        Assert.Equal("80", After(a, "--trim-filenames"));
        Assert.Equal("never", After(a, "--fixup"));
        Assert.Equal("15", After(a, "--socket-timeout"));
        Assert.Contains("--restrict-filenames", a);
        Assert.Contains("--write-info-json", a);
        Assert.Contains("--split-chapters", a);
        Assert.Contains("--no-mtime", a);
        Assert.Equal(2, a.Count(x => x == "--add-header")); // the line without ':' is ignored
        Assert.Equal("youtube:player_client=web", a[a.ToList().LastIndexOf("--extractor-args") + 1]); // the user's comes after ZLM's default and wins
        Assert.Equal("res:720", a[a.ToList().LastIndexOf("--format-sort") + 1]); // the last one wins in yt-dlp, so the user's choice applies
        Assert.True(a.ToList().IndexOf("--no-check-certificates") < a.ToList().IndexOf("--"));
        Assert.Equal("https://example.com/v", a[^1]);
        Assert.DoesNotContain("secret123", string.Join(' ', YtDlpArguments.Redact(a)));
    }

    [Fact]
    public void Default_advanced_options_add_nothing_risky()
    {
        var a = YtDlpArguments.ForDownload(Req(new AdvancedOptions()), Eng);
        Assert.DoesNotContain("--add-header", a);
        Assert.DoesNotContain("--verbose", a);
        Assert.DoesNotContain("--sponsorblock-remove", a);
    }

    [Fact]
    public void Advanced_options_apply_only_in_pro_mode()
    {
        var o = new AdvancedOptions { WriteInfoJson = true };
        Assert.False(new AppSettings { Advanced = o }.NewRequest("https://a.b/c").Advanced.WriteInfoJson);
        Assert.True(new AppSettings { Advanced = o, ShowAdvanced = true }.NewRequest("https://a.b/c").Advanced.WriteInfoJson);
    }

    [Fact]
    public void Preset_is_picked_by_host_and_subdomain()
    {
        var s = new AppSettings
        {
            Presets = [new Preset { Name = "music", UrlPattern = "soundcloud.com, bandcamp.com", Kind = DownloadKind.AudioOnly }, new Preset { Name = "tt", UrlPattern = "tiktok.com" }],
        };
        Assert.Equal("music", s.PresetFor("https://artist.bandcamp.com/track/x")?.Name);
        Assert.Equal("tt", s.PresetFor("https://www.tiktok.com/@a/video/1")?.Name);
        Assert.Null(s.PresetFor("https://nottiktok.com/x"));
        Assert.Null(s.PresetFor("not a url"));
        var r = s.Presets[0].Apply(s.NewRequest("https://soundcloud.com/a/b"));
        Assert.Equal(DownloadKind.AudioOnly, r.Kind);
    }

    [Fact]
    public void Subscription_is_due_after_its_interval()
    {
        var now = DateTimeOffset.Now;
        Assert.True(new Subscription { Url = "u" }.IsDue(now));
        Assert.False(new Subscription { Url = "u", EveryHours = 6, LastChecked = now.AddHours(-5) }.IsDue(now));
        Assert.True(new Subscription { Url = "u", EveryHours = 6, LastChecked = now.AddHours(-6) }.IsDue(now));
        Assert.False(new Subscription { Url = "u", Enabled = false }.IsDue(now));
    }

    [Theory]
    [InlineData("2026.11.01", true)]
    [InlineData("v2.9.9", true)]
    [InlineData("../../evil", false)]
    [InlineData("a?b", false)]
    [InlineData("", false)]
    public void Pinned_tag_must_be_a_plain_release_tag(string tag, bool ok) => Assert.Equal(ok, EngineManager.IsValidTag(tag));

    [Fact]
    public void Headers_are_left_out_of_exported_settings()
    {
        var paths = new AppPaths(TestDir.New());
        var store = new SettingsStore(paths);
        store.Save(new AppSettings { Advanced = new AdvancedOptions { Headers = "Authorization: Bearer topsecret" } });
        var file = Path.Combine(paths.Root, "export.json");
        store.Export(file);
        Assert.DoesNotContain("topsecret", File.ReadAllText(file));
    }
}
