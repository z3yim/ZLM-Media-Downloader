using System.Diagnostics;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines;
using ZLM.MediaDownloader.Engines.Engines;
using ZLM.MediaDownloader.Engines.FFmpeg;
using ZLM.MediaDownloader.Engines.Processes;
using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.Tests;

/// <summary>
/// Real engines, real network. Off unless ZLM_IT=1. Data lives in &lt;repo&gt;/.testdata, never in %LOCALAPPDATA%.
/// Every result is appended to .testdata/it-report.txt so the report quotes what actually happened.
/// </summary>
public sealed class EngineFixture : IAsyncLifetime
{
    public static bool Enabled => Environment.GetEnvironmentVariable("ZLM_IT") == "1";
    public AppPaths Paths { get; } = new(Path.Combine(TestDir.Repo(), ".testdata", "data"));
    public string Out => Directory.CreateDirectory(Path.Combine(TestDir.Repo(), ".testdata", "downloads")).FullName;
    public HttpClient Http { get; } = new() { Timeout = TimeSpan.FromMinutes(30) };
    public EngineManager Engines { get; private set; } = null!;
    public YtDlpClient Client { get; private set; } = null!;

    public static void Report(string line)
    {
        var f = Path.Combine(TestDir.Repo(), ".testdata", "it-report.txt");
        lock (typeof(EngineFixture)) File.AppendAllText(f, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}{Environment.NewLine}");
    }

    public async Task InitializeAsync()
    {
        Engines = new EngineManager(Paths, Http);
        Client = new YtDlpClient(Engines, Paths);
        if (!Enabled) return;
        foreach (var id in Enum.GetValues<EngineId>())
        {
            if (Engines.IsReady(id)) continue;
            var sw = Stopwatch.StartNew();
            var e = await Engines.InstallAsync(id, null, CancellationToken.None);
            Report($"INSTALL {id}: {e.Tag} {e.AssetName} sha256={e.Sha256[..12]}… version='{e.Version}' in {sw.Elapsed.TotalSeconds:0}s");
        }
    }

    public Task DisposeAsync() { Http.Dispose(); return Task.CompletedTask; }

    public DownloadRequest Req(string url) => new() { Url = url, OutputDirectory = Out, MaxHeight = 480, Retries = 3 };
}

[CollectionDefinition("engines")]
public class EngineCollection : ICollectionFixture<EngineFixture>;

[Collection("engines")]
public class IntegrationTests(EngineFixture fx)
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private List<string> _lines = [];

    private async Task<string> Download(DownloadRequest r, string label)
    {
        var lines = _lines = [];
        DownloadProgress? last = null;
        var sw = Stopwatch.StartNew();
        var o = await fx.Client.DownloadAsync(r, new InlineProgress<DownloadProgress>(p => last = p), null, l => { lock (lines) lines.Add(l); }, Ct);
        EngineFixture.Report($"DOWNLOAD {label}: exit={o.ExitCode} error={o.Error} skipped={o.Skipped} files={string.Join(" | ", o.Files.Select(Path.GetFileName))} " +
                             $"lastProgress={last?.Status}/{last?.DownloadedBytes} in {sw.Elapsed.TotalSeconds:0}s {(o.Success ? "" : "text=" + o.ErrorText)}");
        Assert.True(o.Success, $"{o.Error}: {o.ErrorText}");
        var f = o.Files.Last();
        Assert.True(File.Exists(f), f);
        Assert.True(new FileInfo(f).Length > 0);
        return f;
    }

    private async Task<double> Duration(string file) =>
        await new MediaTools(fx.Engines.FfmpegPath, fx.Engines.FfprobePath).ProbeDurationAsync(file, Ct) ?? 0;

    [Fact]
    public async Task Engines_report_versions_and_status()
    {
        if (!EngineFixture.Enabled) return;
        foreach (var id in Enum.GetValues<EngineId>())
        {
            var s = await fx.Engines.GetStatusAsync(id, true, Ct);
            EngineFixture.Report($"STATUS {id}: installed={s.Installed?.Tag} version='{s.Installed?.Version}' latest={s.Latest?.Tag} update={s.UpdateAvailable} error={s.Error}");
            Assert.NotNull(s.Installed);
            Assert.Null(s.Error);
        }
    }

    [Fact]
    public async Task YtDlp_reinstall_then_rollback()
    {
        if (!EngineFixture.Enabled) return;
        await fx.Engines.InstallAsync(EngineId.YtDlp, null, Ct);
        Assert.True((await fx.Engines.GetStatusAsync(EngineId.YtDlp, false, Ct)).HasPrevious);
        fx.Engines.Rollback(EngineId.YtDlp);
        Assert.True(fx.Engines.IsReady(EngineId.YtDlp));
        var v = await fx.Engines.ReadVersionAsync(EngineId.YtDlp, null, Ct);
        EngineFixture.Report($"ROLLBACK yt-dlp: ok, version after rollback '{v}'");
        Assert.False(string.IsNullOrWhiteSpace(v));
    }

    /// <summary>
    /// A release that passes every check but cannot read the sites (here a real, official one that is simply too old) is found
    /// out by the first link: the link is read with the release before it, which is then put back for good.
    /// </summary>
    [Fact]
    public async Task A_release_that_cannot_read_a_site_is_rolled_back_by_itself()
    {
        if (!EngineFixture.Enabled) return;
        var paths = new AppPaths(TestDir.New());
        var e = new EngineManager(paths, fx.Http);
        var good = Directory.CreateDirectory(Path.Combine(paths.Engines, "yt-dlp", "previous")).FullName;
        var bad = Directory.CreateDirectory(e.CurrentDir(EngineId.YtDlp)).FullName;
        foreach (var f in Directory.GetFiles(fx.Engines.CurrentDir(EngineId.YtDlp))) File.Copy(f, Path.Combine(good, Path.GetFileName(f)));
        File.Delete(Path.Combine(good, "proven.txt"));
        await File.WriteAllBytesAsync(Path.Combine(bad, "yt-dlp.exe"), await fx.Http.GetByteArrayAsync("https://github.com/yt-dlp/yt-dlp/releases/download/2023.11.16/yt-dlp.exe"));
        File.WriteAllText(Path.Combine(bad, "release.json"), """{"Tag":"2023.11.16","AssetName":"yt-dlp.exe","Sha256":"old","Published":"2023-11-16T00:00:00Z","Version":"2023.11.16"}""");
        var told = new TaskCompletionSource<string>();
        e.RolledBack += (_, tag) => told.TrySetResult(tag);
        var info = await new YtDlpClient(e, paths).AnalyzeAsync("https://www.tiktok.com/@nasa/video/7708867568920038669", Ct);
        Assert.NotEmpty(info.Formats);
        Assert.Equal("2023.11.16", await told.Task.WaitAsync(TimeSpan.FromSeconds(60)));
        Assert.NotEqual("2023.11.16", e.GetInstalled(EngineId.YtDlp)!.Tag);
        EngineFixture.Report($"AUTO-ROLLBACK: 2023.11.16 rejected, back to {e.GetInstalled(EngineId.YtDlp)!.Tag}");
    }

    /// <summary>Every way an engine can be lost on disk, each in the middle of real work: the same call must still succeed.</summary>
    [Fact]
    public async Task Damaged_or_missing_engines_repair_themselves_during_real_work()
    {
        if (!EngineFixture.Enabled) return;
        const string url = "https://www.tiktok.com/@nasa/video/7708867568920038669";
        var paths = new AppPaths(TestDir.New());
        foreach (var id in Enum.GetValues<EngineId>())
            foreach (var which in new[] { "current", "previous" })
            {
                var to = Directory.CreateDirectory(Path.Combine(paths.Engines, EngineManager.Name(id), which)).FullName;
                foreach (var f in Directory.GetFiles(fx.Engines.CurrentDir(id))) File.Copy(f, Path.Combine(to, Path.GetFileName(f)));
            }
        var repaired = new List<string>();
        var e = new EngineManager(paths, fx.Http);
        e.Repaired += (id, from) => { lock (repaired) repaired.Add($"{id} from {from}"); };
        var client = new YtDlpClient(e, paths);
        var request = new DownloadRequest { Url = url, OutputDirectory = Path.Combine(paths.Root, "out") };

        static void Damage(string exe) { using var s = new FileStream(exe, FileMode.Open); s.SetLength(s.Length / 3); }

        Damage(e.YtDlpPath); // there is a good previous copy; two links fail on it at once
        var both = await Task.WhenAll(client.AnalyzeAsync(url, Ct), client.AnalyzeAsync("https://www.tiktok.com/@nasa/video/7706264639297850637", Ct));
        Assert.All(both, i => Assert.NotEmpty(i.Formats));
        Assert.Equal(["YtDlp from previous copy"], repaired);

        Damage(e.FfmpegPath);
        Assert.True((await client.DownloadAsync(request, null, null, null, Ct)).Success);
        Assert.Contains("FFmpeg from previous copy", repaired);

        File.Delete(e.YtDlpPath); // no previous copy any more
        await Assert.ThrowsAsync<AnalyzeException>(() => client.AnalyzeAsync(url, Ct)); // the automatic care is off: nothing is fetched
        e.MayInstall = () => true;
        Assert.NotEmpty((await client.AnalyzeAsync(url, Ct)).Formats);
        Assert.Equal(3, repaired.Count);

        File.Delete(e.FfprobePath); Damage(e.DenoPath); Directory.Delete(Path.Combine(paths.Engines, "deno", "previous"), true);
        Directory.Delete(request.OutputDirectory, true);
        Assert.True((await client.DownloadAsync(request, null, null, null, Ct)).Success);
        Assert.True(Enum.GetValues<EngineId>().All(e.IsReady));
        await e.SelfTestAsync(EngineId.Deno, null, Ct);
        Assert.Single(Directory.GetFiles(request.OutputDirectory));
        EngineFixture.Report("SELF-REPAIR: " + string.Join(" | ", repaired));
    }

    [Fact]
    public async Task A_damaged_saved_analysis_does_not_stop_the_download()
    {
        if (!EngineFixture.Enabled) return;
        var dir = Directory.CreateTempSubdirectory("zlm-info-").FullName;
        try
        {
            foreach (var junk in new[] { "garbage", "", "{\"id\":\"1\"}" })
            {
                var info = Path.Combine(dir, "x.info.json");
                File.WriteAllText(info, junk);
                var request = new DownloadRequest { Url = "https://www.tiktok.com/@scout2015/video/6718335390845095173", OutputDirectory = Path.Combine(dir, "out" + junk.Length), InfoJsonPath = info };
                var o = await fx.Client.DownloadAsync(request, null, null, null, Ct);
                EngineFixture.Report($"DAMAGED ANALYSIS '{junk}': error={o.Error} files={o.Files.Count} text={o.ErrorText}");
                Assert.True(o.Success, $"{junk}: {o.Error} {o.ErrorText}");
                Assert.Single(Directory.GetFiles(request.OutputDirectory));
            }
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task YouTube_video_and_mp3()
    {
        if (!EngineFixture.Enabled) return;
        const string url = "https://www.youtube.com/watch?v=jNQXAC9IVRw";
        try
        {
            var info = await fx.Client.AnalyzeAsync(url, Ct);
            EngineFixture.Report($"ANALYZE youtube: '{info.Title}' formats={info.Formats.Count} heights={string.Join(",", info.Heights)}");
            var v = await Download(fx.Req(url) with { Container = "mp4" }, "youtube mp4");
            Assert.EndsWith(".mp4", v);
            Assert.InRange(await Duration(v), 18, 20);
            var a = await Download(fx.Req(url) with { Kind = DownloadKind.AudioOnly, AudioFormat = "mp3" }, "youtube mp3");
            Assert.EndsWith(".mp3", a);
        }
        catch (AnalyzeException e) when (e.Code is ErrorCode.BotCheck or ErrorCode.LoginRequired)
        {
            EngineFixture.Report($"ANALYZE youtube: BLOCKED by site ({e.Code}): {e.Message}");
            throw;
        }
    }

    private async Task<Compatibility.Streams> Probe(string file)
    {
        var (_, json, _) = await ProcessRunner.CaptureAsync(fx.Engines.FfprobePath,
            ["-v", "error", "-show_entries", "stream=codec_type,codec_name,pix_fmt,width,height:stream_disposition=attached_pic", "-of", "json", "--", file], Ct);
        return Compatibility.Parse(json);
    }

    [Fact]
    public async Task Compatible_mode_gives_h264_aac_mp4_and_converts_av1()
    {
        if (!EngineFixture.Enabled) return;
        const string url = "https://youtu.be/A2O3qrS40Pg"; // the user's report: AV1 by default, which WMP Legacy cannot play
        var best = await Download(fx.Req(url) with { Container = "mp4", MaxHeight = null }, "youtube best (default)");
        var b = await Probe(best);
        EngineFixture.Report($"PROBE default: video={b.Video} {b.PixelFormat} audio={b.Audio}");
        var copy = Path.Combine(fx.Out, "av1-copy.mp4");
        File.Move(best, copy, true); // same output name: keep it out of the way so the next run really downloads

        var c = await Download(fx.Req(url) with { Container = "mp4", MaxHeight = null, Compatible = true }, "youtube compatible");
        var cs = await Probe(c);
        EngineFixture.Report($"PROBE compatible: video={cs.Video} {cs.PixelFormat} audio={cs.Audio} converted={_lines.Any(l => l.StartsWith("> ffmpeg"))}");
        Assert.EndsWith(".mp4", c);
        Assert.True(cs.VideoOk && cs.AudioOk);
        Assert.DoesNotContain(_lines, l => l.StartsWith("> ffmpeg")); // offered by the source: taken as is, not re-encoded

        // the conversion path, on the AV1 file itself (a site that offers no H.264)
        var av1Length = await Duration(copy);
        var lines = new List<string>();
        var fixedFile = await Compatibility.EnsureAsync(fx.Engines.FfmpegPath, fx.Engines.FfprobePath, copy, Path.Combine(fx.Paths.Temp, "downloads"), null, lines.Add, Ct);
        var f = await Probe(fixedFile);
        EngineFixture.Report($"CONVERT av1 -> video={f.Video} {f.PixelFormat} audio={f.Audio} duration={await Duration(fixedFile):0.0}/{av1Length:0.0}");
        Assert.True(f.VideoOk && f.AudioOk);
        Assert.InRange(await Duration(fixedFile), av1Length - 0.5, av1Length + 0.5);
    }

    private async Task<string> Picture(string file) => (await ProcessRunner.CaptureAsync(fx.Engines.FfprobePath, // size, colours, frame rate, frames
        ["-v", "error", "-select_streams", "V:0", "-count_packets", "-show_entries", "stream=codec_name,width,height,pix_fmt,color_transfer,r_frame_rate,nb_read_packets", "-of", "csv=p=0", "--", file], Ct)).Item2.Trim();

    [Fact]
    public async Task Compatible_mode_keeps_4k60_and_copies_the_sites_aac()
    {
        if (!EngineFixture.Enabled) return;
        const string url = "https://www.youtube.com/watch?v=MYypVaJ0Ysg"; // a phone's 24 s sample: VP9 at 2160p60, H.264 only up to 1080p60
        var f = await Download(fx.Req(url) with { Container = "mp4", MaxHeight = null, Compatible = true, OutputTemplate = "compatible 4k60 %(id)s.%(ext)s" }, "youtube 4K60 compatible");
        var p = await Picture(f);
        EngineFixture.Report($"COMPATIBLE 4K60: {p} ({string.Join(" ; ", _lines.Where(l => l.StartsWith("> ffmpeg") || l.StartsWith("[ZLM]")))})");
        Assert.Equal("h264,3840,2160,yuv420p,bt709,60000/1001,1391", p);
        Assert.Contains(_lines, l => l.StartsWith("> ffmpeg") && l.Contains("-c:a copy"));

        var m4a = await Download(fx.Req(url) with { Kind = DownloadKind.AudioOnly, AudioFormat = "m4a", OutputTemplate = "compatible %(id)s.%(ext)s" }, "youtube m4a");
        Assert.Equal("aac", (await Probe(m4a)).Audio);
        Assert.Contains(_lines, l => l.Contains("Not converting audio"));
    }

    [Theory]
    [InlineData("smpte2084", true)]
    [InlineData("smpte2084", false)]
    [InlineData("arib-std-b67", true)]
    [InlineData("arib-std-b67", false)]
    public async Task Hdr_becomes_sdr_with_the_same_size_and_frames(string light, bool ensure)
    {
        if (!EngineFixture.Enabled) return;
        var dir = Directory.CreateDirectory(Path.Combine(fx.Paths.Temp, "hdr-" + Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            string hdr = Path.Combine(dir, "hdr.mkv"), sdr = Path.Combine(dir, "sdr.mp4");
            var made = await ProcessRunner.RunAsync(fx.Engines.FfmpegPath, ["-v", "error", "-f", "lavfi", "-i", "testsrc2=s=1280x720:r=60:d=1", "-vf",
                $"setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709,zscale=t=linear:npl=100,format=gbrpf32le,zscale=p=bt2020:t={light}:m=bt2020nc:r=tv:npl=100,format=yuv420p10le", "-c:v", "ffv1", hdr], null, null, Ct);
            Assert.Equal(0, made);
            Assert.True((await ProbeHdr(hdr)).Hdr);
            // the way the app goes (the graphics card first), and the way of a PC without one
            if (ensure) sdr = await Compatibility.EnsureAsync(fx.Engines.FfmpegPath, fx.Engines.FfprobePath, hdr, dir, null, l => EngineFixture.Report("HDR " + l), Ct);
            else Assert.Equal(0, await ProcessRunner.RunAsync(fx.Engines.FfmpegPath, Compatibility.FixArguments(hdr, sdr, await ProbeHdr(hdr), gpu: false), null, l => EngineFixture.Report("HDR " + l), Ct));
            Assert.Equal("h264,1280,720,yuv420p,bt709,60/1,60", await Picture(sdr));
        }
        finally { Directory.Delete(dir, true); }
    }

    private async Task<Compatibility.Streams> ProbeHdr(string file) => Compatibility.Parse((await ProcessRunner.CaptureAsync(fx.Engines.FfprobePath,
        ["-v", "error", "-show_entries", "stream=codec_type,codec_name,pix_fmt,color_transfer", "-of", "json", "--", file], Ct)).Item2);

    [Fact]
    public async Task YouTube_subtitles_and_section()
    {
        if (!EngineFixture.Enabled) return;
        const string url = "https://www.youtube.com/watch?v=jNQXAC9IVRw";
        var part = await Download(fx.Req(url) with { Section = "*00:00:02-00:00:05", OutputTemplate = "section %(id)s.%(ext)s" }, "youtube section 2-5s");
        Assert.InRange(await Duration(part), 2, 4.5);
        // This Facebook video has no thumbnail today; the app must say so instead of returning nothing.
        var none = await fx.Client.DownloadAsync(fx.Req("https://www.facebook.com/facebook/videos/10153231379946729/") with { Kind = DownloadKind.Thumbnail }, null, null, null, Ct);
        Assert.Equal(ErrorCode.Unavailable, none.Error);
        var thumb = await Download(fx.Req(url) with { Kind = DownloadKind.Thumbnail }, "youtube thumbnail");
        Assert.Matches(@"\.(jpg|png|webp)$", thumb);
        var sub = await Download(fx.Req(url) with { Kind = DownloadKind.Subtitles, AutoSubtitles = true, SubtitleLanguages = "en", SubtitleFormat = "srt" }, "youtube subtitles");
        Assert.EndsWith(".srt", sub);
    }

    [Fact]
    public async Task Advanced_options_are_accepted_by_real_ytdlp()
    {
        if (!EngineFixture.Enabled) return;
        var dir = Path.Combine(fx.Req("https://x.y").OutputDirectory, "advanced");
        Directory.CreateDirectory(dir);
        var r = fx.Req("https://www.facebook.com/facebook/videos/10153231379946729/") with
        {
            OutputDirectory = dir, OutputTemplate = "adv %(title)s [%(id)s].%(ext)s",
            Advanced = new AdvancedOptions
            {
                RestrictFilenames = true, TrimFilenames = 60, WriteInfoJson = true, SocketTimeout = 20, FileAccessRetries = 2, ExtractorRetries = 2,
                SleepRequests = 0.2, FixupPolicy = "detect_or_warn", Headers = "Accept-Language: en-US", CustomArgs = "--no-check-formats",
            },
        };
        var f = await Download(r, "advanced options");
        Assert.Matches(@"^[\x20-\x7E]+$", Path.GetFileName(f)); // --restrict-filenames: ASCII only
        Assert.True(Path.GetFileName(f).Length <= 64);
        Assert.NotEmpty(Directory.GetFiles(dir, "*.info.json"));
    }

    [Fact]
    public async Task YouTube_playlist_is_listed_flat()
    {
        if (!EngineFixture.Enabled) return;
        var info = await fx.Client.AnalyzeAsync("https://www.youtube.com/playlist?list=PLBCF2DAC6FFB574DE", Ct);
        EngineFixture.Report($"ANALYZE youtube playlist: '{info.Title}' entries={info.Entries.Count} first='{info.Entries.FirstOrDefault()?.Title}'");
        Assert.True(info.IsPlaylist);
        Assert.NotEmpty(info.Entries);
    }

    [Theory]
    [InlineData("tiktok", "https://www.tiktok.com/@leenabhushan/video/6748451240264420610")]
    [InlineData("tiktok", "https://www.tiktok.com/@patroxofficial/video/6742501081818877190")]
    [InlineData("facebook", "https://www.facebook.com/watch/?v=274175099429670")]
    [InlineData("facebook", "https://www.facebook.com/facebook/videos/10153231379946729/")]
    [InlineData("instagram", "https://www.instagram.com/p/aye83DjauH/")]
    [InlineData("instagram", "https://www.instagram.com/reel/CWqAgUZgCku/")]
    public async Task Platform_analyze_and_download(string platform, string url)
    {
        if (!EngineFixture.Enabled) return;
        Assert.Equal(platform, Platform.Detect(url).Id);
        MediaInfo info;
        try { info = await fx.Client.AnalyzeAsync(url, Ct); }
        catch (AnalyzeException e)
        {
            EngineFixture.Report($"PLATFORM {platform} {url}: ANALYZE FAILED {e.Code}: {e.Message}");
            throw;
        }
        var wm = info.Formats.Count(f => f.Watermarked);
        EngineFixture.Report($"PLATFORM {platform}: analyze ok '{info.Title}' formats={info.Formats.Count} watermarked={wm} unwatermarkedVideo={info.HasUnwatermarkedVideo}");
        var file = await Download(fx.Req(url) with { OutputTemplate = platform + " %(id)s.%(ext)s" }, platform);
        if (platform == "tiktok")
        {
            // "[info] <id>: Downloading 1 format(s): <format>" is what yt-dlp really took
            var chosen = _lines.Last(l => l.Contains("format(s): ", StringComparison.Ordinal)).Split("format(s): ")[1].Trim();
            EngineFixture.Report($"TIKTOK format chosen: {chosen}");
            if (info.HasUnwatermarkedVideo) Assert.False(info.Formats.Single(f => f.Id == chosen).Watermarked);
        }
    }

    [Fact]
    public async Task Media_tools_on_a_real_file()
    {
        if (!EngineFixture.Enabled) return;
        var src = await Download(fx.Req("https://www.facebook.com/facebook/videos/10153231379946729/") with { Container = "mp4", OutputTemplate = "tools-src.%(ext)s" }, "tools source");
        var tools = new MediaTools(fx.Engines.FfmpegPath, fx.Engines.FfprobePath)
        {
            Gpu = await GpuProbe.DetectAsync(fx.Engines.FfmpegPath, Ct),
        };
        EngineFixture.Report($"GPU probe: working=[{string.Join(",", tools.Gpu.Working)}] vendor={tools.Gpu.Vendor}");
        var dir = Directory.CreateDirectory(Path.Combine(fx.Out, "tools")).FullName;
        string O(string n) => Path.Combine(dir, n);
        var cases = new (string Name, ToolRequest R)[]
        {
            ("convert mkv gpu", new() { Kind = ToolKind.ConvertVideo, Input = src, Output = O("conv.mkv") }),
            ("convert webm cpu", new() { Kind = ToolKind.ConvertVideo, Input = src, Output = O("conv.webm"), VideoCodec = "vp9", UseGpu = false }),
            ("convert audio flac", new() { Kind = ToolKind.ConvertAudio, Input = src, Output = O("a.flac") }),
            ("extract audio m4a", new() { Kind = ToolKind.ExtractAudio, Input = src, Output = O("a.m4a") }),
            ("trim 2 clips", new() { Kind = ToolKind.TrimVideo, Input = src, Output = O("trim.mp4"), Clips = [new(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3)), new(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(8))], Reencode = true }),
            ("trim audio", new() { Kind = ToolKind.TrimAudio, Input = src, Output = O("trim.mp3"), Clips = [new(TimeSpan.Zero, TimeSpan.FromSeconds(4))], Reencode = true }),
            ("merge", new() { Kind = ToolKind.Merge, Input = src, SecondInput = O("a.m4a"), Output = O("merged.mp4") }),
            ("compress 1.5MB", new() { Kind = ToolKind.Compress, Input = src, Output = O("small.mp4"), TargetSizeMb = 1.5 }),
            ("resize 240p", new() { Kind = ToolKind.Resize, Input = src, Output = O("240.mp4"), Height = 240 }),
            ("fps 15", new() { Kind = ToolKind.ChangeFps, Input = src, Output = O("15fps.mp4"), Fps = 15 }),
            ("frames every 2s", new() { Kind = ToolKind.ExtractFrames, Input = src, Output = Directory.CreateDirectory(O("frames")).FullName, FrameInterval = 2 }),
            ("metadata", new() { Kind = ToolKind.EditMetadata, Input = O("a.m4a"), Output = O("tagged.m4a"), Metadata = new Dictionary<string, string> { ["title"] = "عنوان تجريبي", ["artist"] = "ZLM" } }),
        };
        foreach (var (name, r) in cases)
        {
            var sw = Stopwatch.StartNew();
            var log = new List<string>();
            try
            {
                var outs = await tools.RunAsync(r, null, log.Add, Ct);
                Assert.NotEmpty(outs);
                Assert.All(outs, o => Assert.True(Directory.Exists(o) ? Directory.EnumerateFiles(o).Any() : File.Exists(o) && new FileInfo(o).Length > 0, o));
                EngineFixture.Report($"TOOL {name}: ok -> {string.Join(", ", outs.Select(o => Directory.Exists(o) ? $"{Directory.GetFiles(o).Length} images" : $"{Path.GetFileName(o)} {new FileInfo(o).Length}B"))} in {sw.Elapsed.TotalSeconds:0.0}s");
            }
            catch (Exception e)
            {
                EngineFixture.Report($"TOOL {name}: FAILED {e.Message} {string.Join(" / ", log.TakeLast(3))}");
                throw;
            }
        }
        var small = new FileInfo(O("small.mp4")).Length;
        Assert.True(small < 1.5 * 1024 * 1024 * 1.25, $"compress overshot: {small}");
        // subtitles: soft and burned, with a file name that would break a naive filter string
        var srt = Path.Combine(dir, "sub [x]'s, 1.srt");
        File.WriteAllText(srt, "1\n00:00:00,500 --> 00:00:04,000\nمرحبا ZLM\n");
        foreach (var burn in new[] { false, true })
        {
            var outs = await tools.RunAsync(new ToolRequest { Kind = ToolKind.EmbedSubtitles, Input = src, SecondInput = srt, Output = O(burn ? "burned.mp4" : "softsub.mp4"), BurnSubtitles = burn }, null, null, Ct);
            Assert.True(File.Exists(outs[0]));
            EngineFixture.Report($"TOOL subtitles burn={burn}: ok {new FileInfo(outs[0]).Length}B");
        }
    }

    [Fact]
    public async Task Closing_the_job_kills_a_running_download()
    {
        if (!EngineFixture.Enabled) return;
        using var job = new JobObject();
        foreach (var f in Directory.EnumerateFiles(fx.Out, "crash-test*")) File.Delete(f);
        var args = YtDlpArguments.ForDownload(fx.Req("https://www.facebook.com/facebook/videos/10153231379946729/") with
            { RateLimit = "50K", OutputTemplate = "crash-test.%(ext)s" }, fx.Client.Locations);
        var baseline = Process.GetProcessesByName("yt-dlp").Length + Process.GetProcessesByName("ffmpeg").Length;
        var started = new TaskCompletionSource();
        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var run = ProcessRunner.RunAsync(fx.Engines.YtDlpPath, args, l => { if (l.StartsWith(YtDlpProgressParser.Prefix)) started.TrySetResult(); }, _ => { }, cts.Token, null, job);
        await started.Task.WaitAsync(TimeSpan.FromMinutes(2));
        var before = Process.GetProcessesByName("yt-dlp").Length;
        job.Dispose(); // the same thing Windows does when ZLM crashes or is killed
        var sw = Stopwatch.StartNew();
        var code = await run.WaitAsync(TimeSpan.FromSeconds(20));
        await Task.Delay(1000);
        var after = Process.GetProcessesByName("yt-dlp").Length + Process.GetProcessesByName("ffmpeg").Length;
        EngineFixture.Report($"CRASH job close: engine processes baseline={baseline} during={before} after={after}; exit code {code}, {sw.ElapsedMilliseconds}ms after the job closed");
        Assert.True(before > baseline);
        Assert.Equal(baseline, after);
    }
}
