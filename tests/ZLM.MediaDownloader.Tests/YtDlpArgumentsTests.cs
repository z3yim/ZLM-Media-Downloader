using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.Tests;

public class YtDlpArgumentsTests
{
    private static readonly EngineLocations Eng = new(@"C:\e\yt-dlp.exe", @"C:\e\ffmpeg", @"C:\e\deno.exe", @"C:\e\cache");
    private static DownloadRequest Req(string url = "https://example.com/v?id=1&x=y") => new() { Url = url, OutputDirectory = @"D:\تحميلات\مجلد" };
    private static string After(IReadOnlyList<string> a, string opt) => a[a.ToList().IndexOf(opt) + 1];

    [Fact]
    public void Url_is_last_after_double_dash()
    {
        var a = YtDlpArguments.ForDownload(Req(), Eng);
        Assert.Equal("--", a[^2]);
        Assert.Equal("https://example.com/v?id=1&x=y", a[^1]);
        Assert.Equal(@"D:\تحميلات\مجلد", After(a, "--paths"));
        Assert.Contains("--ignore-config", a);
        Assert.Equal(@"deno:C:\e\deno.exe", After(a, "--js-runtimes"));
    }

    [Theory]
    [InlineData("-o C:\\evil")]
    [InlineData("--exec calc")]
    [InlineData("file:///C:/Windows/win.ini")]
    [InlineData("javascript:alert(1)")]
    [InlineData("")]
    public void Rejects_non_http_input(string url) =>
        Assert.Throws<ArgumentException>(() => YtDlpArguments.ForDownload(Req(url), Eng));

    [Fact]
    public void Shell_metacharacters_stay_inside_one_argument()
    {
        var a = YtDlpArguments.ForAnalyze("https://example.com/a&calc.exe|whoami", Eng);
        Assert.Single(a, s => s.Contains("whoami"));
        Assert.DoesNotContain("--exec", a);
    }

    [Fact]
    public void Compatible_mode_keeps_the_full_resolution_and_frame_rate_and_never_reencodes_in_yt_dlp()
    {
        var a = YtDlpArguments.ForDownload(Req() with { Compatible = true, MaxHeight = 1080 }, Eng);
        var f = After(a, "--format");
        Assert.DoesNotContain("vcodec", f); // a codec filter would take 1080p H.264 with 4K on offer
        Assert.Equal("res:1080,fps,+hdr,vcodec:h264", After(a, "--format-sort")); // H.264 only among equals
        Assert.StartsWith("res,fps,", After(YtDlpArguments.ForDownload(Req() with { Compatible = true }, Eng), "--format-sort"));
        Assert.Contains("+ba[acodec~='^(mp4a|aac)']", f);
        Assert.EndsWith("/b", f); // still downloads when the site offers no H.264; the file is converted afterwards
        Assert.Equal("mp4", After(a, "--merge-output-format"));
        Assert.DoesNotContain("--recode-video", a);
        Assert.DoesNotContain("hdr:12", string.Join(' ', a));

        var best = YtDlpArguments.ForDownload(Req(), Eng);
        Assert.DoesNotContain("264", After(best, "--format") + After(best, "--format-sort")); // highest quality stays the default
    }

    [Fact]
    public void Compatibility_converts_only_what_does_not_play_everywhere()
    {
        const string av1 = """
            {"streams":[{"codec_name":"av1","codec_type":"video","pix_fmt":"yuv420p","disposition":{"attached_pic":0}},
              {"codec_name":"aac","codec_type":"audio","disposition":{"attached_pic":0}},
              {"codec_name":"mjpeg","codec_type":"video","pix_fmt":"yuvj420p","disposition":{"attached_pic":1}}]}
            """;
        var s = ZLM.MediaDownloader.Engines.FFmpeg.Compatibility.Parse(av1);
        Assert.Equal(("av1", "aac"), (s.Video, s.Audio));
        Assert.False(s.VideoOk);
        Assert.True(s.AudioOk);
        var args = ZLM.MediaDownloader.Engines.FFmpeg.Compatibility.FixArguments("in.mp4", "out.mp4", s, gpu: false);
        Assert.Equal("libx264", After(args, "-c:v"));
        Assert.Equal("copy", After(args, "-c:a"));
        Assert.DoesNotContain("-r", args);           // same frame rate
        Assert.Equal("0:V:0?", After(args, "-map")); // the real video, not the cover picture
        Assert.DoesNotContain("-vf", args);          // same resolution, colours untouched
        Assert.Equal("h264_nvenc", After(ZLM.MediaDownloader.Engines.FFmpeg.Compatibility.FixArguments("in.mp4", "out.mp4", s, gpu: true), "-c:v"));

        var hdr = ZLM.MediaDownloader.Engines.FFmpeg.Compatibility.Parse(
            """{"streams":[{"codec_name":"vp9","codec_type":"video","pix_fmt":"yuv420p10le","color_transfer":"smpte2084"}]}""");
        Assert.True(hdr.Hdr);
        Assert.Contains("tonemap", After(ZLM.MediaDownloader.Engines.FFmpeg.Compatibility.FixArguments("in.mp4", "out.mp4", hdr, gpu: false), "-vf"));
        Assert.Contains("libplacebo", After(ZLM.MediaDownloader.Engines.FFmpeg.Compatibility.FixArguments("in.mp4", "out.mp4", hdr, gpu: true), "-vf"));

        var ok = ZLM.MediaDownloader.Engines.FFmpeg.Compatibility.Parse(
            """{"streams":[{"codec_name":"h264","codec_type":"video","pix_fmt":"yuv420p"},{"codec_name":"aac","codec_type":"audio"}]}""");
        Assert.True(ok.VideoOk && ok.AudioOk);
        Assert.False(ZLM.MediaDownloader.Engines.FFmpeg.Compatibility.Parse(
            """{"streams":[{"codec_name":"h264","codec_type":"video","pix_fmt":"yuv420p10le"},{"codec_name":"opus","codec_type":"audio"}]}""") is { VideoOk: true } or { AudioOk: true });
    }

    [Fact]
    public void Tiktok_prefers_unwatermarked_with_fallback()
    {
        var f = After(YtDlpArguments.ForDownload(Req() with { MaxHeight = 1080 }, Eng), "--format");
        Assert.StartsWith("bv*[format_note!*=?watermark]+ba", f);
        Assert.EndsWith("/b", f); // still downloads when only the watermarked copy exists
    }

    [Fact]
    public void Audio_only_extracts_with_chosen_format()
    {
        var a = YtDlpArguments.ForDownload(Req() with { Kind = DownloadKind.AudioOnly, AudioFormat = "flac" }, Eng);
        Assert.Contains("--extract-audio", a);
        Assert.Equal("flac", After(a, "--audio-format"));
        Assert.Equal("ba/ba/b", After(a, "--format"));
        a = YtDlpArguments.ForDownload(Req() with { Kind = DownloadKind.AudioOnly, AudioFormat = "m4a" }, Eng);
        Assert.StartsWith("ba[acodec~='^(mp4a|aac)']/", After(a, "--format")); // copied, not encoded again
    }

    [Theory]
    [InlineData("https://www.tiktok.com/@a/video/1", true)]
    [InlineData("https://vm.tiktok.com/ZMabc123/", true)]
    [InlineData("https://nottiktok.com/x", false)]
    [InlineData("https://www.instagram.com/reel/abc/", false)]
    public void Tiktok_audio_is_the_sound_of_the_video_not_the_attached_song(string url, bool fromVideo)
    {
        foreach (var format in new[] { "mp3", "m4a", "flac", "wav" })
        {
            var f = After(YtDlpArguments.ForDownload(Req() with { Url = url, Kind = DownloadKind.AudioOnly, AudioFormat = format }, Eng), "--format");
            Assert.Equal(fromVideo, f == "b[format_note!*=?watermark]/b");
            Assert.Equal(!fromVideo, f.StartsWith("ba", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Cookies_only_when_set_and_password_never_in_redacted_log()
    {
        Assert.DoesNotContain("--cookies-from-browser", YtDlpArguments.ForDownload(Req(), Eng));
        var a = YtDlpArguments.ForDownload(Req() with { CookiesFromBrowser = "firefox", VideoPassword = "hunter2" }, Eng);
        Assert.Equal("firefox", After(a, "--cookies-from-browser"));
        Assert.DoesNotContain("hunter2", YtDlpArguments.Redact(a));
    }

    [Fact]
    public void Section_and_date_filter_are_passed()
    {
        var a = YtDlpArguments.ForDownload(Req() with { Section = "*00:01:00-00:02:30", DateAfter = "20250101" }, Eng);
        Assert.Equal("*00:01:00-00:02:30", After(a, "--download-sections"));
        Assert.Equal("20250101", After(a, "--dateafter"));
    }

    [Fact]
    public void Speed_limit_forces_one_fragment_thread()
    {
        Assert.Equal("4", After(YtDlpArguments.ForDownload(Req(), Eng), "--concurrent-fragments"));
        var a = YtDlpArguments.ForDownload(Req() with { RateLimit = "2M" }, Eng);
        Assert.Equal("1", After(a, "--concurrent-fragments"));
        Assert.Equal("2M", After(a, "--limit-rate"));
    }
    [Fact]
    public void Download_starts_from_the_analysis_json_only_while_that_file_exists()
    {
        var json = Path.Combine(Path.GetTempPath(), $"zlm-test-{Guid.NewGuid():N}.info.json");
        File.WriteAllText(json, "{}");
        try
        {
            var a = YtDlpArguments.ForDownload(Req() with { InfoJsonPath = json }, Eng);
            Assert.Equal(json, a[^1]);
            Assert.Equal("--load-info-json", a[^2]);
            Assert.DoesNotContain("--", a);                       // no link: yt-dlp does not read the site again
            Assert.Contains("--concurrent-fragments", a);          // same download options as from the link
        }
        finally { File.Delete(json); }
        var b = YtDlpArguments.ForDownload(Req() with { InfoJsonPath = json }, Eng); // file gone: from the link
        Assert.Equal("--", b[^2]);
        Assert.DoesNotContain("--load-info-json", b);
        Assert.Throws<ArgumentException>(() => YtDlpArguments.ForDownload(Req("file:///C:/x") with { InfoJsonPath = json }, Eng));
    }

    [Fact]
    public void A_dropped_connection_is_waited_out_with_growing_pauses()
    {
        var a = YtDlpArguments.ForDownload(Req(), Eng).ToList();
        var sleeps = a.Select((v, i) => (v, i)).Where(x => x.v == "--retry-sleep").Select(x => a[x.i + 1]).ToList();
        Assert.Equal(["http:exp=1:30", "fragment:exp=1:30"], sleeps);
    }

    [Fact]
    public void A_robot_check_is_never_asked_around() // no other YouTube client is named, when reading or downloading
    {
        Assert.DoesNotContain("--extractor-args", YtDlpArguments.ForAnalyze("https://www.youtube.com/watch?v=aqz-KE-bpKQ", Eng));
        Assert.DoesNotContain("--extractor-args", YtDlpArguments.ForDownload(Req(), Eng));
    }
}
