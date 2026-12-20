using System.Net;
using System.Security.Cryptography;
using System.Text;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines;
using ZLM.MediaDownloader.Engines.Engines;
using ZLM.MediaDownloader.Engines.Processes;
using ZLM.MediaDownloader.Engines.YtDlp;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.Tests;

/// <summary>1.1.7: one description for every failure, whatever the site, the window or the step.</summary>
public class SettingsSafetyTests
{
    [Fact]
    public void Damaged_settings_come_back_from_the_save_before()
    {
        var paths = new AppPaths(TestDir.New());
        var store = new SettingsStore(paths);
        store.Save(new AppSettings { Language = "ar", MaxConcurrent = 5 });
        store.Save(store.Current with { Theme = "dark" });
        File.WriteAllBytes(paths.Settings, new byte[300]); // what a power loss leaves behind
        var read = SettingsStore.Read(paths.Settings);
        Assert.Equal(("ar", 5), (read.Language, read.MaxConcurrent));
        new SettingsStore(paths).Load(); // the app starts: the file itself is good again
        Assert.Equal("ar", System.Text.Json.JsonDocument.Parse(File.ReadAllText(paths.Settings)).RootElement.GetProperty("Language").GetString());
        File.Delete(paths.Settings); // lost altogether
        Assert.Equal("ar", SettingsStore.Read(paths.Settings).Language);
        File.WriteAllText(paths.Settings + ".bak", "{");
        Assert.Equal(new AppSettings().Language, SettingsStore.Read(paths.Settings).Language);
    }

    [Fact]
    public void A_folder_that_cannot_be_written_never_stops_the_app()
    {
        var paths = new AppPaths(TestDir.New());
        var store = new SettingsStore(paths);
        store.Save(new AppSettings { Language = "ar" });
        Exception? failed = null;
        store.SaveFailed += e => failed = e;
        using (File.Open(paths.Settings, FileMode.Open, FileAccess.Read, FileShare.None)) store.Save(store.Current with { Language = "en" });
        Assert.NotNull(failed);
        Assert.Equal("en", store.Current.Language);
        Assert.Equal("ar", SettingsStore.Read(paths.Settings).Language);
    }

    [Fact]
    public async Task Output_that_cannot_be_handled_never_leaves_an_engine_hanging()
    {
        var cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        await Assert.ThrowsAsync<InvalidOperationException>(() => ProcessRunner.RunAsync(cmd, ["/c", "for /L %i in (1,1,4000) do @echo 0123456789012345678901234567890123456789"],
            _ => throw new FormatException("x"), null, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(60)));
    }
}

/// <summary>A download only ever adds files to the user's folder: each has its own work folder, and a taken name gets a number.</summary>
public class WorkFolderTests
{
    private static DownloadRequest Req(string dir, DownloadKind kind = DownloadKind.VideoAudio) =>
        new() { Url = "https://www.youtube.com/watch?v=aqz-KE-bpKQ", OutputDirectory = dir, Kind = kind };

    private static string Put(string dir, string name, string text) { var f = Path.Combine(dir, name); File.WriteAllText(f, text); return f; }

    [Fact]
    public void Two_at_once_never_share_a_folder_and_a_retry_gets_the_same_one()
    {
        var temp = TestDir.New();
        var r = Req(@"C:\out");
        string first;
        using (var a = WorkFolder.Take(temp, r))
        using (var b = WorkFolder.Take(temp, r))
        using (var c = WorkFolder.Take(temp, r with { Kind = DownloadKind.AudioOnly }))
        {
            first = a.Parts;
            Assert.Equal(3, new[] { a.Parts, b.Parts, c.Parts }.Distinct().Count());
        }
        Put(first, "x.part", "half");
        using var again = WorkFolder.Take(temp, r with { CookiesFromBrowser = "edge" }); // signed in meanwhile: still the same download
        Assert.Equal(first, again.Parts);
        Assert.True(File.Exists(Path.Combine(again.Parts, "x.part")));
    }

    [Fact]
    public void A_file_that_is_there_is_never_replaced_or_removed()
    {
        var (temp, dir) = (TestDir.New(), TestDir.New());
        Put(dir, "a.mp4", "the user's own");
        string[] Save(string text)
        {
            using var w = WorkFolder.Take(temp, Req(dir));
            var done = w.Deliver([Put(w.Finished, "a.mp4", text)], dir);
            w.Clear();
            return [.. done.Select(f => Path.GetFileName(f)!)];
        }
        Assert.Equal(["a (2).mp4"], Save("new"));
        Assert.Equal(["a (2).mp4"], Save("new")); // the same content again: not a third copy
        Assert.Equal(["a (3).mp4"], Save("other"));
        Assert.Equal(["the user's own", "new", "other"], new[] { "a.mp4", "a (2).mp4", "a (3).mp4" }.Select(f => File.ReadAllText(Path.Combine(dir, f))));
        Assert.Equal(3, Directory.GetFiles(dir).Length);
        Assert.Empty(Directory.GetFileSystemEntries(temp)); // only the work folder was cleaned
    }

    [Fact]
    public void Files_that_belong_together_get_the_same_number_and_keep_their_subfolder()
    {
        var (temp, dir) = (TestDir.New(), TestDir.New());
        Directory.CreateDirectory(Path.Combine(dir, "ch"));
        Put(dir, @"ch\a.srt", "mine");
        using var w = WorkFolder.Take(temp, Req(dir));
        Directory.CreateDirectory(Path.Combine(w.Finished, "ch"));
        Put(w.Finished, @"ch\a.srt", "new");
        var done = w.Deliver([Put(w.Finished, @"ch\a.mp4", "video")], dir);
        Assert.Equal(Path.Combine(dir, "ch", "a (2).mp4"), Assert.Single(done));
        Assert.Equal(("mine", "new"), (File.ReadAllText(Path.Combine(dir, @"ch\a.srt")), File.ReadAllText(Path.Combine(dir, @"ch\a (2).srt"))));
    }

    [Fact]
    public async Task Many_at_the_same_moment_all_end_up_in_the_folder()
    {
        var (temp, dir) = (TestDir.New(), TestDir.New());
        var all = await Task.WhenAll(Enumerable.Range(0, 12).Select(i => Task.Run(() =>
        {
            using var w = WorkFolder.Take(temp, Req(dir));
            return w.Deliver([Put(w.Finished, "a.mp4", "n" + i)], dir)[0];
        })));
        Assert.Equal(12, all.Distinct().Count());
        Assert.Equal(Enumerable.Range(0, 12).Select(i => "n" + i).Order(), all.Select(f => File.ReadAllText(f)).Order());
    }
}

/// <summary>"1080p" is the shorter side, so an upright video is neither called more than it is nor cut down by a limit.</summary>
public class UprightVideoTests
{
    [Fact]
    public void A_limit_counts_the_shorter_side_and_falls_back_to_the_next_size_up()
    {
        static MediaFormat F(int w, int h) => new($"{w}", "mp4", w, h, 30, "avc1", "mp4a", 1000 * w, false, null, null, null, null);
        var m = MediaInfo.Parse("{\"id\":\"1\",\"title\":\"t\"}") with { Formats = [F(576, 1024), F(1080, 1920), F(1440, 2560)] };
        Assert.Equal([1440, 1080, 576], m.Heights);
        Assert.Equal(1080, m.VideoUpTo(1080).Max(f => f.Lines));
        Assert.Equal(576, m.VideoUpTo(480).Single().Lines);
        Assert.Equal(1_080_000, m.EstimateSize(1080, false).Bytes);
        var a = YtDlpArguments.ForDownload(new DownloadRequest { Url = "https://www.tiktok.com/@a/video/1", OutputDirectory = @"C:\out", MaxHeight = 1080, Compatible = true }, new(@"C:\e", null, null, null)).ToList();
        Assert.StartsWith("res:1080,fps", a[a.IndexOf("--format-sort") + 1]);
        Assert.DoesNotContain("height<=", string.Join(' ', a));
    }
}

/// <summary>The place for a second engine: when it is asked, and above all when it is not.</summary>
public class MediaEnginesTests
{
    private sealed class Fake(string name, ErrorCode error, string site = "") : IMediaEngine
    {
        public int Reads, Downloads;
        public string Name => name;
        public bool CanRead(string url) => url.Contains(site, StringComparison.Ordinal);
        public Task<MediaInfo> AnalyzeAsync(string url, CancellationToken ct, string? proxy, int? ip, string? cookies)
        {
            Reads++;
            return error == ErrorCode.None ? Task.FromResult(MediaInfo.Parse("{\"id\":\"1\",\"title\":\"t\"}")) : throw new AnalyzeException(error, name);
        }
        public Task<DownloadOutcome> DownloadAsync(DownloadRequest r, IProgress<DownloadProgress>? p, Action<StageInfo>? s, Action<string>? l, CancellationToken ct)
        {
            Downloads++;
            return Task.FromResult(new DownloadOutcome(error == ErrorCode.None ? 0 : 1, [], error, name));
        }
    }
    private const string Link = "https://www.tiktok.com/@nasa/video/1";
    private static readonly DownloadRequest Request = new() { Url = Link, OutputDirectory = "x" };

    [Fact]
    public async Task An_alternative_takes_over_after_a_technical_fault_and_also_downloads_what_it_read()
    {
        Fake main = new("main", ErrorCode.SiteChanged), other = new("other", ErrorCode.None);
        var engines = new MediaEngines(main, other);
        var info = await engines.AnalyzeAsync(Link, default);
        Assert.Equal("other", info.Engine);
        Assert.True((await engines.DownloadAsync(Request with { Engine = info.Engine }, null, null, null, default)).Success);
        Assert.Equal((0, 1), (main.Downloads, other.Downloads));
        Assert.True((await engines.DownloadAsync(Request, null, null, null, default)).Success); // a fault during the download
        Assert.Equal((1, 2), (main.Downloads, other.Downloads));
    }

    [Theory]
    [InlineData(ErrorCode.BotCheck)] [InlineData(ErrorCode.LoginRequired)] [InlineData(ErrorCode.Private)] [InlineData(ErrorCode.GeoBlocked)]
    [InlineData(ErrorCode.Drm)] [InlineData(ErrorCode.RateLimited)] [InlineData(ErrorCode.Unavailable)] [InlineData(ErrorCode.Network)]
    public async Task A_refusal_by_the_site_is_never_worked_around(ErrorCode refusal)
    {
        Fake main = new("main", refusal), other = new("other", ErrorCode.None);
        var engines = new MediaEngines(main, other);
        Assert.Equal(refusal, (await Assert.ThrowsAsync<AnalyzeException>(() => engines.AnalyzeAsync(Link, default))).Code);
        Assert.Equal(refusal, (await engines.DownloadAsync(Request, null, null, null, default)).Error);
        Assert.Equal((0, 0), (other.Reads, other.Downloads));
    }

    [Fact]
    public async Task The_main_engines_reason_is_kept_when_nothing_helps()
    {
        Fake main = new("main", ErrorCode.SiteChanged), broken = new("broken", ErrorCode.Unknown), elsewhere = new("elsewhere", ErrorCode.None, "instagram");
        var engines = new MediaEngines(main, broken, elsewhere);
        Assert.Equal("main", (await Assert.ThrowsAsync<AnalyzeException>(() => engines.AnalyzeAsync(Link, default))).Message);
        Assert.Equal("main", (await engines.DownloadAsync(Request, null, null, null, default)).ErrorText);
        Assert.Equal(0, elsewhere.Reads);
        Assert.Equal(ErrorCode.SiteChanged, (await Assert.ThrowsAsync<AnalyzeException>(() => new MediaEngines(main).AnalyzeAsync(Link, default))).Code);
    }
}

public class FailureTests
{
    [Fact]
    public void An_engine_that_ends_without_an_error_has_crashed()
    {
        Assert.Equal(ErrorCode.EngineBroken, ErrorClassifier.Classify([]));
        Assert.Equal(ErrorCode.EngineBroken, ErrorClassifier.Classify(["", "WARNING: [TikTok] something minor"]));
        Assert.Equal(ErrorCode.Unknown, ErrorClassifier.Classify(["ERROR: something new"]));
    }

    /// <summary>What yt-dlp 2026.12.12 really writes when the connection drops during the cover and the video (2026-12-20).</summary>
    [Fact]
    public void A_dropped_connection_is_not_called_a_conversion_problem()
    {
        var lines = new List<string>();
        foreach (var l in new[]
        {
            "WARNING: Unable to download video thumbnail originCover: 41032 bytes read, 46816 more expected",
            "WARNING: Unable to download video thumbnail cover: HTTP Error 404: Not Found",
            "ERROR: Preprocessing: Error opening output files: Invalid argument",
            "ERROR: ", // followed by a bare carriage return
            "[download] Got error: ('Connection aborted.', RemoteDisconnected('Remote end closed connection without response')). Giving up after 1 retries",
        }) YtDlpClient.AddError(lines, l);
        Assert.Equal(ErrorCode.Network, ErrorClassifier.Classify(lines));
        Assert.StartsWith("[download] Got error", ErrorClassifier.LastErrorLine(lines));
    }

    // the engine's real words (links and ids shortened)
    [Theory]
    [InlineData("ERROR: [youtube] x: Sign in to confirm your age. This video may be inappropriate for some users.", ErrorCode.LoginRequired)]
    [InlineData("ERROR: [youtube] x: Requested format is not available. Use --list-formats for a list of available formats", ErrorCode.FormatMissing)]
    [InlineData("ERROR: [youtube] x: This live event will begin in 3 hours.", ErrorCode.LiveNotSupported)]
    [InlineData("ERROR: unable to download video data: HTTP Error 403: Forbidden", ErrorCode.Expired)]
    [InlineData("ERROR: [TikTok] 1: Unable to download webpage: HTTP Error 404: Not Found (caused by <HTTPError 404: Not Found>)", ErrorCode.Unavailable)]
    [InlineData("ERROR: [TikTok] 1: Unable to download webpage: HTTP Error 503: Service Unavailable", ErrorCode.SiteDown)]
    [InlineData("ERROR: [facebook] 1: Unable to extract video data; please report this issue on https://github.com/…", ErrorCode.SiteChanged)]
    [InlineData("ERROR: [facebook] 1: Cannot parse data; please report this issue", ErrorCode.SiteChanged)]
    [InlineData("ERROR: [Instagram] D: There is no video in this post", ErrorCode.NoVideo)]
    [InlineData("ERROR: [Instagram] D: Requested content is not available, rate-limit reached or login required. Use --cookies", ErrorCode.LoginRequired)]
    [InlineData("ERROR: Unable to download webpage: The read operation timed out", ErrorCode.Network)]
    [InlineData("ERROR: [download] Got error: HTTPSConnectionPool: Read timed out. Giving up after 10 retries", ErrorCode.Network)]
    [InlineData("ERROR: unable to open for writing: [Errno 13] Permission denied: 'D:\\x.mp4.part'", ErrorCode.SaveDenied)]
    [InlineData("ERROR: Postprocessing: Conversion failed!", ErrorCode.ProcessingFailed)]
    [InlineData("ERROR: ffmpeg not found. Please install or provide the path using --ffmpeg-location", ErrorCode.EngineMissing)]
    [InlineData("ERROR: Failed to decrypt with DPAPI. See https://github.com/…", ErrorCode.CookiesUnreadable)]
    public void Names_the_true_cause(string line, ErrorCode expected) => Assert.Equal(expected, ErrorClassifier.Classify([line]));

    [Theory]
    [InlineData(DownloadKind.VideoAudio, null, 0, ErrorCode.Network, FailStage.Start)]   // never "stopped" when nothing had arrived
    [InlineData(DownloadKind.VideoAudio, null, 5, ErrorCode.Network, FailStage.Video)]
    [InlineData(DownloadKind.AudioOnly, null, 5, ErrorCode.Network, FailStage.Audio)]
    [InlineData(DownloadKind.VideoAudio, "Merger", 5, ErrorCode.ProcessingFailed, FailStage.Merge)]
    [InlineData(DownloadKind.AudioOnly, "ExtractAudio", 5, ErrorCode.ProcessingFailed, FailStage.Convert)]
    [InlineData(DownloadKind.VideoAudio, "MoveFiles", 5, ErrorCode.Unknown, FailStage.Save)]
    [InlineData(DownloadKind.VideoAudio, null, 5, ErrorCode.DiskFull, FailStage.Save)]
    [InlineData(DownloadKind.VideoAudio, "Merger", 5, ErrorCode.EngineBroken, FailStage.Engine)]
    public void Names_the_step(DownloadKind kind, string? step, long bytes, ErrorCode code, FailStage expected) =>
        Assert.Equal(expected, Failure.StageOf(kind, step, bytes, code));

    /// <summary>Whatever goes wrong, the user is never left without a useful button (only a text that is not a link needs none).</summary>
    [Fact]
    public void Every_cause_has_an_action_and_words_in_both_languages()
    {
        foreach (var lang in new[] { "en", "ar" })
        {
            Loc.SetLanguage(lang);
            foreach (var stage in Enum.GetValues<FailStage>()) Assert.NotEqual("fail." + stage, Loc.T("fail." + stage));
            foreach (var code in Enum.GetValues<ErrorCode>().Where(c => c != ErrorCode.None))
            {
                Assert.NotEqual("err." + code, Loc.T("err." + code));
                var f = new Failure(FailStage.Read, code);
                if (code is not (ErrorCode.InvalidUrl or ErrorCode.Unsupported)) Assert.True(f.CanRetry || f.CanOpenPage, code.ToString());
                if (f.NeedsSignIn || f.NeedsRepair) Assert.True(f.CanRetry, code.ToString()); // after the cure the same thing is tried again
            }
        }
    }

    [Theory]
    [InlineData(ErrorCode.Network)]
    [InlineData(ErrorCode.Expired)]
    [InlineData(ErrorCode.RateLimited)]
    [InlineData(ErrorCode.SiteDown)]
    [InlineData(ErrorCode.Unknown)]
    [InlineData(ErrorCode.ProcessingFailed)]
    [InlineData(ErrorCode.SaveDenied)]
    [InlineData(ErrorCode.BotCheck)]
    public void Passing_causes_can_be_retried(ErrorCode code) => Assert.True(new Failure(FailStage.Read, code).CanRetry);

    [Fact]
    public void Photo_posts_offer_sound_but_no_video()
    {
        var photo = MediaInfo.Parse("""{"id":"1","title":"t","formats":[{"format_id":"audio","ext":"mp3","vcodec":"none","acodec":"mp3"}]}""");
        Assert.False(photo.MayHaveVideo);
        Assert.True(photo.MayHaveAudio);
        var unknown = MediaInfo.Parse("""{"id":"1","title":"t","formats":[{"format_id":"hd","ext":"mp4"}]}"""); // Facebook: codecs not told
        Assert.True(unknown.MayHaveVideo && unknown.MayHaveAudio);
        var silent = MediaInfo.Parse("""{"id":"1","title":"t","formats":[{"format_id":"v","ext":"mp4","vcodec":"h264","acodec":"none"}]}""");
        Assert.False(silent.MayHaveAudio);
    }

    [Fact]
    public void Logged_engine_text_keeps_no_links()
    {
        Assert.Equal("[youtube] x: see https://github.com/… and https://www.tiktok.com/…",
            UrlText.HideLinks("[youtube] x: see https://github.com/yt-dlp/wiki?a=1 and https://www.tiktok.com/@someone/video/123"));
    }

    [Fact]
    public void Settings_of_the_old_designs_still_load()
    {
        var f = Path.Combine(TestDir.New(), "settings.json");
        foreach (var design in new[] { "aurora", "mica", "studio" })
        {
            File.WriteAllText(f, $$"""{ "Design": "{{design}}", "UiVersion": 2, "Theme": "dark", "DefaultAudioFormat": "m4a", "MinimizeToTray": true }""");
            var s = SettingsStore.Read(f);
            Assert.Equal(("dark", "m4a", true, 2), (s.Theme, s.DefaultAudioFormat, s.MinimizeToTray, s.UiVersion));
        }
    }
}

public class EngineSafetyTests
{
    /// <summary>Answers like GitHub, from memory.</summary>
    private sealed class FakeGitHub(Func<string, HttpContent?> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            Task.FromResult(answer(r.RequestUri!.AbsoluteUri) is { } c ? new HttpResponseMessage(HttpStatusCode.OK) { Content = c } : new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    private sealed class Drops(byte[] first) : Stream // a connection lost in the middle of the file
    {
        private int _at;
        public override int Read(byte[] b, int o, int n)
        {
            if (_at >= first.Length) throw new IOException("connection lost");
            n = Math.Min(n, first.Length - _at); Array.Copy(first, _at, b, o, n); _at += n; return n;
        }
        public override bool CanRead => true; public override bool CanSeek => false; public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException(); public override long Position { get => _at; set { } }
        public override void Flush() { } public override long Seek(long o, SeekOrigin s) => 0; public override void SetLength(long v) { } public override void Write(byte[] b, int o, int n) { }
    }

    private static readonly byte[] File1 = Encoding.ASCII.GetBytes("new engine");
    private static string Sha(byte[] b) => Convert.ToHexStringLower(SHA256.HashData(b));
    private static string Fixture(string name) => Path.Combine(TestDir.Repo(), "tests", "fixtures", "yt-dlp-2026.12.12", name);

    private static (EngineManager Engines, AppPaths Paths) Make(Func<string, HttpContent?> answer)
    {
        var paths = new AppPaths(TestDir.New());
        return (new EngineManager(paths, new HttpClient(new FakeGitHub(answer))), paths);
    }

    private static string Release(string sha) => $$"""
        {"tag_name":"2026.12.12","assets":[{"name":"yt-dlp.exe","size":10,"updated_at":"2026-12-12T00:00:00Z","digest":"sha256:{{sha}}","browser_download_url":"https://github.com/yt-dlp/yt-dlp/releases/download/2026.12.12/yt-dlp.exe"}]}
        """;

    private static void Put(EngineManager e, EngineId id, string which, string text)
    {
        var dir = Path.Combine(Path.GetDirectoryName(e.CurrentDir(id))!, which);
        Directory.CreateDirectory(dir);
        foreach (var f in id == EngineId.FFmpeg ? ["ffmpeg.exe", "ffprobe.exe"] : new[] { EngineManager.Name(id) + ".exe" }) File.WriteAllText(Path.Combine(dir, f), text);
        File.WriteAllText(Path.Combine(dir, "release.json"), $$"""{"Tag":"{{text}}","AssetName":"a","Sha256":"{{text}}","Published":"2026-12-01T00:00:00Z","Version":"{{text}}"}""");
    }

    private static string Text(EngineManager e) => File.ReadAllText(e.YtDlpPath);

    [Fact]
    public void Only_the_makers_signature_is_accepted()
    {
        var data = File.ReadAllBytes(Fixture("SHA2-256SUMS"));
        var sig = File.ReadAllBytes(Fixture("SHA2-256SUMS.sig"));
        Assert.True(EngineSignatures.YtDlpSigned(data, sig));
        var changed = (byte[])data.Clone(); changed[10] ^= 1;
        Assert.False(EngineSignatures.YtDlpSigned(changed, sig));
        var forged = (byte[])sig.Clone(); forged[^5] ^= 1;
        Assert.False(EngineSignatures.YtDlpSigned(data, forged));
        Assert.False(EngineSignatures.YtDlpSigned(data, sig[..40]));
        Assert.False(EngineSignatures.YtDlpSigned(data, []));
        using var other = RSA.Create(2048);
        Assert.False(EngineSignatures.PgpSigned(data, sig, other));
    }

    [Theory]
    [InlineData("damaged")]   // the file is not the one whose hash was published
    [InlineData("unsigned")]  // the hash matches, but the makers never signed it
    [InlineData("dropped")]   // the connection is lost half-way
    [InlineData("offline")]
    public async Task A_failed_update_leaves_the_working_engine_alone(string how)
    {
        var (e, paths) = Make(url => how == "offline" ? null
            : url.Contains("api.github.com", StringComparison.Ordinal) ? new StringContent(Release(how == "damaged" ? Sha([1]) : Sha(File1)))
            : url.EndsWith(".sig", StringComparison.Ordinal) ? new ByteArrayContent(File.ReadAllBytes(Fixture("SHA2-256SUMS.sig")))
            : url.EndsWith("SHA2-256SUMS", StringComparison.Ordinal) ? new ByteArrayContent(File.ReadAllBytes(Fixture("SHA2-256SUMS")))
            : how == "dropped" ? new StreamContent(new Drops(File1[..4])) : new ByteArrayContent(File1));
        Put(e, EngineId.YtDlp, "current", "old");
        await Assert.ThrowsAnyAsync<Exception>(() => e.InstallAsync(EngineId.YtDlp, null, CancellationToken.None));
        Assert.Equal("old", Text(e));
        Assert.False(Directory.EnumerateFileSystemEntries(paths.Temp).Any()); // nothing half-downloaded stays
    }

    [Fact]
    public async Task No_engine_is_replaced_while_it_is_used()
    {
        var (e, _) = Make(_ => null);
        Put(e, EngineId.YtDlp, "current", "bad"); Put(e, EngineId.YtDlp, "previous", "good");
        var download = await e.UseAsync(CancellationToken.None);
        var second = await e.UseAsync(CancellationToken.None); // uses never wait for each other
        var swap = e.RejectCurrentAsync(EngineId.YtDlp, CancellationToken.None);
        await Task.Delay(200);
        Assert.False(swap.IsCompleted);
        Assert.Equal("bad", Text(e));
        download.Dispose(); download.Dispose(); // letting go twice counts once
        await Task.Delay(100);
        Assert.False(swap.IsCompleted);
        second.Dispose();
        await swap.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal("good", Text(e));
        (await e.UseAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5))).Dispose();
    }

    [Fact]
    public async Task A_rejected_release_is_not_offered_again()
    {
        var bad = Sha(File1);
        var (e, _) = Make(_ => new StringContent(Release(bad)));
        Put(e, EngineId.YtDlp, "current", bad); Put(e, EngineId.YtDlp, "previous", "good");
        var told = "";
        e.RolledBack += (_, tag) => told = tag;
        await e.RejectCurrentAsync(EngineId.YtDlp, CancellationToken.None);
        Assert.Equal(bad, told);
        Assert.Equal("good", e.GetInstalled(EngineId.YtDlp)!.Tag);
        Assert.False((await e.GetStatusAsync(EngineId.YtDlp, true, CancellationToken.None)).UpdateAvailable);
    }

    [Fact]
    public async Task A_lost_record_of_the_installed_release_does_not_stop_updates()
    {
        var (e, _) = Make(_ => new StringContent(Release(Sha(File1))));
        Put(e, EngineId.YtDlp, "current", "old");
        File.WriteAllText(Path.Combine(e.CurrentDir(EngineId.YtDlp), "release.json"), "{ cut off");
        Assert.True((await e.GetStatusAsync(EngineId.YtDlp, true, CancellationToken.None)).UpdateAvailable);
    }

    [Fact]
    public void A_swap_cut_short_by_a_power_loss_is_completed()
    {
        var (e, _) = Make(_ => null);
        Put(e, EngineId.YtDlp, "previous", "old");      // current was moved away, the new one never arrived
        Put(e, EngineId.Deno, "current", "new"); Put(e, EngineId.Deno, "previous", "old"); // a finished swap stays as it is
        Directory.CreateDirectory(e.CurrentDir(EngineId.FFmpeg)); // nothing to go back to: installed again later
        e.Recover();
        Assert.Equal("old", Text(e));
        Assert.Equal("new", File.ReadAllText(e.DenoPath));
        Assert.False(e.IsReady(EngineId.FFmpeg));
    }

    [Fact]
    public void A_new_release_is_checked_against_the_old_one_until_it_has_read_the_site()
    {
        var (e, _) = Make(_ => null);
        Put(e, EngineId.YtDlp, "current", "new");
        Assert.Null(e.UnprovenFallback("tiktok")); // nothing to compare with
        Put(e, EngineId.YtDlp, "previous", "old");
        Assert.NotNull(e.UnprovenFallback("tiktok"));
        e.MarkProven("tiktok");
        Assert.Null(e.UnprovenFallback("tiktok"));
        Assert.NotNull(e.UnprovenFallback("facebook"));
    }
}
