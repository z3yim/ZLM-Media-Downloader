using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Data;
using ZLM.MediaDownloader.Engines;
using ZLM.MediaDownloader.Engines.FFmpeg;
using ZLM.MediaDownloader.Engines.Processes;
using ZLM.MediaDownloader.Engines.YtDlp;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.Tests;

internal static class TestDir
{
    public static string New() { var d = Path.Combine(Path.GetTempPath(), "zlm-test-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }
    public static string Repo()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "ZLM.MediaDownloader.sln"))) d = d.Parent;
        return d?.FullName ?? throw new DirectoryNotFoundException("repo root");
    }
}

public class ClassifierAndParsingTests
{
    [Theory]
    [InlineData("ERROR: [youtube] x: Sign in to confirm you’re not a bot.", ErrorCode.BotCheck)]
    [InlineData("ERROR: [youtube] x: Private video. Sign in if you've been granted access", ErrorCode.Private)]
    [InlineData("ERROR: Unable to download webpage: <urlopen error [Errno 11001] getaddrinfo failed>", ErrorCode.Network)]
    [InlineData("ERROR: unable to write data: [Errno 28] No space left on device", ErrorCode.DiskFull)]
    [InlineData("ERROR: Unsupported URL: https://example.com/", ErrorCode.Unsupported)]
    [InlineData("ERROR: [vimeo] 1: This video is DRM protected", ErrorCode.Drm)]
    [InlineData("ERROR: HTTP Error 429: Too Many Requests", ErrorCode.RateLimited)]
    [InlineData("ERROR: [youtube] x: Video unavailable", ErrorCode.Unavailable)]
    [InlineData("ERROR: something new", ErrorCode.Unknown)]
    public void Classifies_errors(string line, ErrorCode expected) => Assert.Equal(expected, ErrorClassifier.Classify([line]));

    [Fact]
    public void Only_passing_errors_are_retried_by_themselves()
    {
        Assert.True(ErrorClassifier.IsTransient(ErrorCode.Network));
        Assert.False(ErrorClassifier.IsTransient(ErrorCode.DiskFull));
        Assert.False(ErrorClassifier.IsTransient(ErrorCode.Private));
        Assert.Equal(ErrorCode.NoAudio, ErrorClassifier.Classify(["ERROR: Postprocessing: WARNING: unable to obtain file audio codec with ffprobe"]));
        Assert.False(ErrorClassifier.IsTransient(ErrorCode.NoAudio)); // a silent video stays silent: no automatic retry
    }

    [Fact]
    public void Parses_tiktok_watermark_formats_and_estimates_size()
    {
        var json = """
        {"id":"7","title":"t","duration":10,"formats":[
          {"format_id":"download","ext":"mp4","vcodec":"h264","acodec":"aac","height":1024,"format_note":"watermarked","filesize":900},
          {"format_id":"h264_540p","ext":"mp4","vcodec":"h264","acodec":"aac","height":1024,"filesize_approx":1000}]}
        """;
        var m = MediaInfo.Parse(json);
        Assert.True(m.HasUnwatermarkedVideo);
        Assert.True(m.HasWatermarkedVariant);
        Assert.Equal([1024], m.Heights);
        var (bytes, estimate) = m.EstimateSize(null, false);
        Assert.NotNull(bytes);
        Assert.True(estimate || bytes == 900);
    }

    [Fact]
    public void Size_of_a_stream_without_a_listed_size_comes_from_its_bitrate()
    {
        var m = MediaInfo.Parse("""
        {"id":"y","title":"t","duration":10,"formats":[
          {"format_id":"a","ext":"m4a","vcodec":"none","acodec":"mp4a","tbr":128,"filesize":160000},
          {"format_id":"hls-2160","ext":"mp4","vcodec":"vp9","acodec":"none","height":2160,"tbr":1000}]}
        """);
        Assert.Equal((1_250_000L + 160_000L, true), m.EstimateSize(null, false));
    }

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=x", "youtube")]
    [InlineData("https://youtu.be/x", "youtube")]
    [InlineData("https://vm.tiktok.com/abc/", "tiktok")]
    [InlineData("https://www.facebook.com/watch?v=1", "facebook")]
    [InlineData("https://fb.watch/abc", "facebook")]
    [InlineData("https://www.instagram.com/reel/abc/", "instagram")]
    [InlineData("https://x.com/a/status/1", "other")] // only the four platforms are supported
    [InlineData("https://evil-youtube.com/watch", "other")]
    [InlineData("not a url", "other")]
    public void Detects_platform(string url, string id) => Assert.Equal(id, Platform.Detect(url).Id);

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=t3fFU1ZfNao&t=5", "t3fFU1ZfNao")]
    [InlineData("https://youtu.be/t3fFU1ZfNao?si=1qf8", "t3fFU1ZfNao")]
    [InlineData("https://m.youtube.com/shorts/abcdefghijk", "abcdefghijk")]
    [InlineData("https://www.youtube.com/live/abcdefghijk?feature=share", "abcdefghijk")]
    [InlineData("https://music.youtube.com/watch?v=t3fFU1ZfNao&list=RDAMVM", "t3fFU1ZfNao")]
    [InlineData("https://www.youtube.com/watch?app=desktop&list=PL1&index=3&v=t3fFU1ZfNao&t=1m5s", "t3fFU1ZfNao")]
    [InlineData("https://www.youtube-nocookie.com/embed/t3fFU1ZfNao?start=9", "t3fFU1ZfNao")]
    [InlineData("https://www.youtube.com/playlist?list=PLabcdefghijk", null)]
    [InlineData("https://www.youtube.com/watch?v=short", null)]
    [InlineData("https://evil-youtube.com/watch?v=t3fFU1ZfNao", null)]
    [InlineData("https://www.tiktok.com/@a/video/1", null)]
    public void Finds_youtube_video_id(string url, string? id) => Assert.Equal(id, ZLM.MediaDownloader.Engines.YtDlp.YtDlpClient.YouTubeId(url));

    [Fact]
    public void Extracts_links_from_text()
    {
        var l = UrlText.Extract("خذ هذا https://youtu.be/a و https://youtu.be/a\nثم http://vimeo.com/1, https://www.tiktok.com/@a/video/1, وليس ftp://x");
        Assert.Equal(["https://youtu.be/a", "https://www.tiktok.com/@a/video/1"], l);
    }

    [Theory]
    [InlineData("https://youtu.be/A2O3qrS40Pg?si=1UfVwpJdnchkyxTi", "https://youtu.be/A2O3qrS40Pg?si=1UfVwpJdnchkyxTi")]
    [InlineData("  https://www.instagram.com/reel/Chunk8-jurw/\r\n", "https://www.instagram.com/reel/Chunk8-jurw/")]
    [InlineData("https://www.tiktok.com/@a/video/1.", "https://www.tiktok.com/@a/video/1")]
    [InlineData("https://fb.watch/abc/", "https://fb.watch/abc/")]
    [InlineData("https://www.facebook.com/share/v/1AbCdEfGh/?mibextid=wwXIfr", "https://www.facebook.com/share/v/1AbCdEfGh/?mibextid=wwXIfr")]
    [InlineData("https://vm.tiktok.com/ZMabc123/", "https://vm.tiktok.com/ZMabc123/")]
    [InlineData("https://vt.tiktok.com/ZSabc123/?k=1", "https://vt.tiktok.com/ZSabc123/?k=1")]
    [InlineData("https://www.tiktok.com/@a.b/video/1?is_from_webapp=1&sender_device=pc", "https://www.tiktok.com/@a.b/video/1?is_from_webapp=1&sender_device=pc")]
    [InlineData("https://www.instagram.com/p/DheAOX4kUiw/?utm_source=ig_web_copy_link&igsh=MzRlODBiNWFlZA==", "https://www.instagram.com/p/DheAOX4kUiw/?utm_source=ig_web_copy_link&igsh=MzRlODBiNWFlZA==")]
    [InlineData("https://m.youtube.com/shorts/abcdefghijk?feature=share", "https://m.youtube.com/shorts/abcdefghijk?feature=share")]
    [InlineData("\u200E\u2066https://youtu.be/abc\u2069\u200F\r\n", "https://youtu.be/abc")] // marks right-to-left text and chat apps add
    [InlineData("\uFEFF<https://youtu.be/abc>", "https://youtu.be/abc")]
    [InlineData("\"https://youtu.be/abc\"\u00A0", "https://youtu.be/abc")]
    [InlineData("look at this https://youtu.be/abc", null)]                  // plain text with a link in it
    [InlineData("https://youtu.be/a https://youtu.be/b", null)]               // two links
    [InlineData("https://vimeo.com/1", null)]                                 // another site
    [InlineData("https://evil.example/?u=https://youtu.be/abc", null)]        // a supported link inside another
    [InlineData("hello", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void A_copied_link_counts_only_when_it_is_the_whole_text(string? text, string? expected) =>
        Assert.Equal(expected, UrlText.Copied(text));
}

[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public sealed class WindowsStartTests : IDisposable
{
    private readonly string _root = @"Software\ZLM Software Tests\" + Guid.NewGuid().ToString("N"); // never Windows' own list
    public void Dispose() => Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(_root, throwOnMissingSubKey: false);
    private WindowsStart New(string command = "\"C:\\a b\\app.exe\" --startup") => new("App", command, _root);

    private void Windows(byte first)
    {
        using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(_root + @"\Explorer\StartupApproved\Run");
        k.SetValue("App", new byte[] { first, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 });
    }

    [Fact]
    public void Off_at_first_then_on_and_off_again_leaves_no_entry()
    {
        var s = New();
        Assert.False(s.IsOn);
        s.Set(false); // nothing there yet: no error
        s.Set(true);
        Assert.True(s.IsOn);
        s.Set(false);
        Assert.False(s.IsOn);
        using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(_root + @"\Run");
        Assert.Empty(k!.GetValueNames());
    }

    [Theory]
    [InlineData(0x02, true)]
    [InlineData(0x06, true)]
    [InlineData(0x03, false)]
    [InlineData(0x07, false)]
    public void Off_in_windows_itself_wins_and_is_not_changed(byte first, bool on)
    {
        Windows(first);
        var s = New();
        s.Set(true);
        Assert.Equal(on, s.IsOn);
        Assert.Equal(!on, s.OffInWindows);
        using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(_root + @"\Explorer\StartupApproved\Run");
        Assert.Equal(first, ((byte[])k!.GetValue("App")!)[0]);
    }

    [Fact]
    public void An_entry_of_another_copy_is_not_this_one()
    {
        New("\"D:\\old\\app.exe\" --startup").Set(true);
        Assert.False(New().IsOn);
    }
}

public class StorageTests
{
    [Fact]
    public void Copied_links_are_detected_from_the_first_start()
    {
        var fresh = new SettingsStore(new AppPaths(TestDir.New())).Load().Upgraded(); // a clean installation passes through the upgrade too
        Assert.True(fresh.ClipboardMonitor);
        Assert.False(fresh.AskDetect);
        Assert.False(fresh.MinimizeToTray);
        Assert.Equal(4, fresh.UiVersion);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void An_update_leaves_detection_off_and_asks_once(int version)
    {
        var paths = new AppPaths(TestDir.New());
        File.WriteAllText(paths.Settings, $$"""{ "UiVersion": {{version}}, "ClipboardMonitor": false, "MinimizeToTray": true, "NotifyDone": false, "DefaultMaxHeight": 1080, "DefaultAudioFormat": "m4a", "Theme": "light" }""");
        var before = new SettingsStore(paths).Load();
        var now = before.Upgraded();
        Assert.Equal(before with { UiVersion = 4, AskDetect = true }, now); // nothing else changes, detection included

        new SettingsStore(paths).Save(now with { AskDetect = false }); // "Leave off"
        var again = new SettingsStore(paths).Load();
        Assert.Same(again, again.Upgraded());
        Assert.False(again.ClipboardMonitor || again.AskDetect);
    }

    [Fact]
    public void An_update_does_not_ask_who_already_turned_detection_on()
    {
        var now = new AppSettings { UiVersion = 3, ClipboardMonitor = true }.Upgraded();
        Assert.True(now.ClipboardMonitor);
        Assert.False(now.AskDetect);
    }

    [Fact]
    public void Settings_round_trip_and_bad_json_falls_back()
    {
        var paths = new AppPaths(TestDir.New());
        var s = new SettingsStore(paths);
        s.Save(s.Load() with { MaxConcurrent = 5, Language = "ar", Proxy = "http://user:secret@proxy:8080" });
        Assert.Equal(5, new SettingsStore(paths).Load().MaxConcurrent);

        var export = Path.Combine(paths.Root, "export.json");
        s.Export(export);
        Assert.DoesNotContain("secret", File.ReadAllText(export));

        File.WriteAllText(paths.Settings, "{ broken");
        Assert.Equal(3, new SettingsStore(paths).Load().MaxConcurrent);
    }

    [Fact]
    public void Automatic_engine_check_is_on_for_old_files_and_off_starts_nothing()
    {
        var paths = new AppPaths(TestDir.New());
        var now = DateTimeOffset.UtcNow;
        // a settings file from before the switch existed: the key is missing, so the check stays on
        File.WriteAllText(paths.Settings, """{ "Language": "ar", "LastEngineCheck": null }""");
        var old = new SettingsStore(paths).Load();
        Assert.True(old.AutoUpdateEngines);
        Assert.True(old.EngineIsDue("yt-dlp", now));
        Assert.False((old with { LastEngineCheck = now.AddHours(-2) }).EngineIsDue("yt-dlp", now)); // at most daily, also from a 1.1.8 file
        Assert.True((old with { LastEngineCheck = now.AddDays(-2) }).EngineIsDue("yt-dlp", now));

        // off: no update check, whatever the last check time
        var store = new SettingsStore(paths);
        store.Save(old with { AutoUpdateEngines = false });
        var off = new SettingsStore(paths).Load();
        Assert.False(off.AutoUpdateEngines);
        Assert.Contains("\"AutoUpdateEngines\": false", File.ReadAllText(paths.Settings));
        Assert.False(off.EngineIsDue("yt-dlp", now));
        Assert.False((off with { LastEngineCheck = now.AddDays(-30) }).EngineIsDue("yt-dlp", now));
    }

    [Fact]
    public void Each_engine_has_its_own_schedule_that_survives_a_restart_and_slows_down_after_failures()
    {
        var paths = new AppPaths(TestDir.New());
        var now = DateTimeOffset.UtcNow;
        new SettingsStore(paths).Save(new AppSettings().WithEngineCheck("yt-dlp", true, now).WithEngineCheck("deno", false, now));
        var s = new SettingsStore(paths).Load(); // the next start
        Assert.False(s.EngineIsDue("yt-dlp", now.AddHours(23)));
        Assert.True(s.EngineIsDue("yt-dlp", now.AddHours(24)));
        Assert.True(s.EngineIsDue("ffmpeg", now)); // never looked up: not held back by the others
        Assert.False(s.EngineIsDue("deno", now.AddMinutes(59)));
        Assert.True(s.EngineIsDue("deno", now.AddHours(1)));
        foreach (var hours in new[] { 2, 4, 8, 16, 24, 24 })
        {
            s = s.WithEngineCheck("deno", false, now);
            Assert.False(s.EngineIsDue("deno", now.AddHours(hours - 0.1)));
            Assert.True(s.EngineIsDue("deno", now.AddHours(hours)));
        }
        Assert.Equal(0, s.WithEngineCheck("deno", true, now).CheckOf("deno").Failures); // reached again: daily again
        Assert.True(s.EngineIsDue("yt-dlp", now.AddDays(-3))); // the PC's clock was set back
    }

    [Fact]
    public void Job_store_saves_queries_and_never_stores_password()
    {
        var paths = new AppPaths(TestDir.New());
        var store = new SqliteJobStore(paths.Database);
        var j = new DownloadJob { Request = new DownloadRequest { Url = "https://youtu.be/a", OutputDirectory = "C:\\o", VideoPassword = "hunter2", Advanced = new AdvancedOptions { Headers = "X-Auth: hunter3" } }, Title = "عنوان 100% _x", MediaId = "youtube:a" };
        store.Save(j);
        Assert.True(j.Id > 0);
        Assert.Single(store.LoadUnfinished());
        j.Status = JobStatus.Completed;
        store.Save(j);
        Assert.True(store.HasCompleted("youtube:a"));
        Assert.False(store.HasCompleted("youtube:b"));
        Assert.Single(store.Query(new HistoryQuery(Search: "100%")));
        Assert.Empty(store.Query(new HistoryQuery(Search: "zzz")));
        Assert.Empty(store.LoadUnfinished());
        foreach (var f in new[] { paths.Database, paths.Database + "-wal" }.Where(File.Exists))
        {
            using var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var ms = new MemoryStream(); fs.CopyTo(ms);
            { var raw = System.Text.Encoding.Latin1.GetString(ms.ToArray()); Assert.DoesNotContain("hunter2", raw); Assert.DoesNotContain("hunter3", raw); }
        }
    }

    [Fact]
    public void Paths_inside_check_blocks_traversal()
    {
        Assert.True(AppPaths.IsInside(@"C:\a\b\c.txt", @"C:\a\b"));
        Assert.False(AppPaths.IsInside(@"C:\a\b\..\x.txt", @"C:\a\b"));
        Assert.False(AppPaths.IsInside(@"C:\a\bb\x.txt", @"C:\a\b"));
        Assert.False(AppPaths.IsInside(@"C:\a\b", @"C:\a\b"));
    }

    [Fact]
    public void Cache_clear_only_touches_cache_and_temp()
    {
        var root = TestDir.New();
        var paths = new AppPaths(root);
        var keep = Path.Combine(root, "keep.txt");
        File.WriteAllText(keep, "x");
        File.WriteAllText(Path.Combine(paths.Cache, "c.bin"), new string('x', 100));
        Directory.CreateDirectory(Path.Combine(paths.Temp, "sub"));
        File.WriteAllText(Path.Combine(paths.Temp, "sub", "t.part"), "x");
        var cache = new CacheManager(paths);
        Assert.Equal(101, cache.SizeBytes());
        Assert.Equal(2, cache.Clear());
        Assert.Equal(0, cache.SizeBytes());
        Assert.True(File.Exists(keep));
        Assert.True(Directory.Exists(paths.Engines));
    }

    [Fact]
    public void Exit_cleanup_removes_leftovers_but_keeps_engines_settings_and_outside_files()
    {
        var root = Path.Combine(Path.GetTempPath(), "zlm-clean-" + Guid.NewGuid().ToString("N"));
        var outside = root + "-outside.txt"; // a sibling that only shares the name prefix
        try
        {
            var paths = new AppPaths(root);
            File.WriteAllText(outside, "x");
            File.WriteAllText(paths.Settings, "{}");
            File.WriteAllText(Path.Combine(paths.Engines, "yt-dlp.exe"), "x");
            File.WriteAllText(Path.Combine(paths.Logs, "zlm-20261214.log"), "x");
            File.WriteAllText(paths.Database, "x");
            File.WriteAllText(paths.Database + "-wal", "x");
            File.WriteAllText(Path.Combine(root, "crash.dmp"), "x");
            Directory.CreateDirectory(Path.Combine(paths.Temp, "downloads"));
            File.WriteAllText(Path.Combine(paths.Temp, "downloads", "video.f137.mp4.part"), "x");
            File.WriteAllText(Path.Combine(paths.Cache, "thumb.jpg"), "x");

            new CacheManager(paths).CleanAll();

            Assert.True(File.Exists(paths.Settings));
            Assert.True(File.Exists(Path.Combine(paths.Engines, "yt-dlp.exe")));
            Assert.True(File.Exists(outside));
            Assert.Empty(Directory.EnumerateFileSystemEntries(paths.Temp));
            Assert.Empty(Directory.EnumerateFileSystemEntries(paths.Cache));
            Assert.Empty(Directory.EnumerateFileSystemEntries(paths.Logs));
            Assert.False(File.Exists(paths.Database));
            Assert.False(File.Exists(paths.Database + "-wal"));
            Assert.False(File.Exists(Path.Combine(root, "crash.dmp")));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
            File.Delete(outside);
        }
    }
}

public class QueueTests
{
    private sealed class MemStore : IJobStore
    {
        private long _id;
        public List<DownloadJob> Saved { get; } = [];
        public void Save(DownloadJob j) { lock (Saved) { if (j.Id == 0) { j.Id = ++_id; Saved.Add(j); } } }
        public IReadOnlyList<DownloadJob> LoadUnfinished() => Saved.Where(j => !j.IsFinished).ToList();
        public IReadOnlyList<DownloadJob> Query(HistoryQuery q) => Saved;
        public bool HasCompleted(string mediaId) => false;
        public void Delete(long id) => Saved.RemoveAll(j => j.Id == id);
        public void ClearFinished() { }
    }

    private static DownloadRequest R(int i) => new() { Url = $"https://example.com/{i}", OutputDirectory = "C:\\o" };

    private static async Task Until(Func<bool> c)
    {
        var sw = Stopwatch.StartNew();
        while (!c()) { if (sw.ElapsedMilliseconds > 5000) throw new TimeoutException(); await Task.Delay(10); }
    }

    [Fact]
    public async Task Respects_concurrency_then_completes()
    {
        var gates = new Dictionary<string, TaskCompletionSource<DownloadOutcome>>();
        var running = 0; var peak = 0;
        DownloadRunner runner = async (req, p, st, log, ct) =>
        {
            var tcs = new TaskCompletionSource<DownloadOutcome>(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (gates) gates[req.Url] = tcs;
            var n = Interlocked.Increment(ref running); lock (gates) peak = Math.Max(peak, n);
            try { return await tcs.Task; } finally { Interlocked.Decrement(ref running); }
        };
        var q = new DownloadQueue(runner, new MemStore(), () => new AppSettings { MaxConcurrent = 2 });
        var jobs = Enumerable.Range(1, 5).Select(i => q.Enqueue(R(i))).ToList();
        await Until(() => { lock (gates) return gates.Count == 2; });
        Assert.Equal(2, jobs.Count(j => j.Status == JobStatus.Downloading));
        Assert.Equal(1, jobs[2].QueuePosition);
        for (var done = 0; done < 5; done++)
        {
            await Until(() => { lock (gates) return gates.Count > 0; });
            TaskCompletionSource<DownloadOutcome> g; lock (gates) { var k = gates.Keys.First(); g = gates[k]; gates.Remove(k); }
            g.SetResult(new DownloadOutcome(0, ["C:\\o\\f.mp4"], ErrorCode.None, null));
        }
        await Until(() => jobs.All(j => j.Status == JobStatus.Completed));
        Assert.Equal(2, peak);
        Assert.All(jobs, j => Assert.Equal("C:\\o\\f.mp4", j.OutputPath));
    }

    [Fact]
    public async Task Pause_resume_cancel_and_network_retry()
    {
        var calls = 0;
        DownloadRunner runner = async (req, p, st, log, ct) =>
        {
            var n = Interlocked.Increment(ref calls);
            if (req.Url.EndsWith("/net") && n < 3) return new DownloadOutcome(1, [], ErrorCode.Network, "timed out");
            if (req.Url.EndsWith("/disk")) return new DownloadOutcome(1, [], ErrorCode.DiskFull, "full");
            if (req.Url.EndsWith("/slow")) await Task.Delay(Timeout.Infinite, ct);
            return new DownloadOutcome(0, ["f"], ErrorCode.None, null);
        };
        var q = new DownloadQueue(runner, new MemStore(), () => new AppSettings { MaxConcurrent = 3, AutoRetries = 3 }) { RetryDelay = TimeSpan.FromMilliseconds(5) };

        var net = q.Enqueue(new DownloadRequest { Url = "https://e.com/net", OutputDirectory = "C:\\o" });
        await Until(() => net.Status == JobStatus.Completed);
        Assert.Equal(3, net.Attempts);

        var disk = q.Enqueue(new DownloadRequest { Url = "https://e.com/disk", OutputDirectory = "C:\\o" });
        await Until(() => disk.Status == JobStatus.Failed);
        Assert.Equal(1, disk.Attempts); // never retried automatically

        var slow = q.Enqueue(new DownloadRequest { Url = "https://e.com/slow", OutputDirectory = "C:\\o" });
        await Until(() => slow.Status == JobStatus.Downloading);
        q.Pause(slow);
        await Until(() => slow.Status == JobStatus.Paused);
        q.Resume(slow);
        await Until(() => slow.Status == JobStatus.Downloading);
        q.Cancel(slow);
        await Until(() => slow.Status == JobStatus.Cancelled);
        Assert.Equal(ErrorCode.Cancelled, slow.Error);
    }

    [Fact]
    public async Task HasWork_holds_between_two_tries_and_ends_with_the_last_job() // Setup closes the app when it is false
    {
        var calls = 0;
        DownloadRunner runner = (_, _, _, _, _) => Task.FromResult(Interlocked.Increment(ref calls) < 3
            ? new DownloadOutcome(1, [], ErrorCode.Network, "timed out") : new DownloadOutcome(0, ["f"], ErrorCode.None, null));
        var q = new DownloadQueue(runner, new MemStore(), () => new AppSettings { AutoRetries = 3 }) { RetryDelay = TimeSpan.FromMilliseconds(5) };
        var early = false;
        DownloadJob? job = null;
        q.ActiveCountChanged += () => early |= !q.HasWork && job is { IsFinished: false };
        Assert.False(q.HasWork);
        job = q.Enqueue(R(1));
        Assert.True(q.HasWork);
        await Until(() => job.IsFinished && !q.HasWork);
        Assert.False(early);
    }

    [Fact]
    public void Restore_marks_running_jobs_interrupted()
    {
        var store = new MemStore();
        var j = new DownloadJob { Request = R(1) };
        store.Save(j);
        j.Status = JobStatus.Downloading;
        var q = new DownloadQueue((_, _, _, _, _) => throw new InvalidOperationException(), store, () => new AppSettings());
        q.Restore();
        Assert.Equal(JobStatus.Interrupted, Assert.Single(q.Jobs).Status);
    }

    [Fact]
    public void Rejects_bad_url_on_enqueue()
    {
        var q = new DownloadQueue((_, _, _, _, _) => throw new InvalidOperationException(), new MemStore(), () => new AppSettings());
        Assert.Throws<ArgumentException>(() => q.Enqueue(new DownloadRequest { Url = "--exec calc", OutputDirectory = "C:\\o" }));
        Assert.Empty(q.Jobs);
    }
}

public class ProcessSafetyTests
{
    [Fact]
    public void Job_object_kills_children_when_closed()
    {
        if (!OperatingSystem.IsWindows()) return;
        var job = new JobObject();
        var p = Process.Start(new ProcessStartInfo("ping", ["-n", "60", "127.0.0.1"]) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true })!;
        job.Attach(p);
        Assert.False(p.HasExited);
        job.Dispose(); // what Windows does when the app crashes: the last handle closes
        Assert.True(p.WaitForExit(5000), "child survived its job");
    }
}

public class ToolTests
{
    private static readonly MediaTools Tools = new("ffmpeg.exe", "ffprobe.exe");

    [Fact]
    public void Compress_computes_bitrate_from_target_size()
    {
        var a = Tools.Build(new ToolRequest { Kind = ToolKind.Compress, Input = "in.mp4", Output = "out.mp4", TargetSizeMb = 10, UseGpu = false }, 80);
        Assert.Equal("845k", a[a.ToList().IndexOf("-b:v") + 1]); // 10 MB * 8192 / 80 s * 0.95 = 973 kbps - 128 audio
        Assert.Equal("out.mp4", a[^1]);
        Assert.Contains("libx264", a);
    }

    [Fact]
    public void Metadata_values_stay_single_arguments()
    {
        var a = Tools.Build(new ToolRequest { Kind = ToolKind.EditMetadata, Input = "in.mp3", Output = "out.mp3", Metadata = new Dictionary<string, string> { ["title"] = "a\" -y & calc" } }, null);
        Assert.Contains("title=a\" -y & calc", a);
    }

    [Fact]
    public void Numbered_path_for_multi_clip() => Assert.Equal(Path.Combine("C:\\o", "v_02.mp4"), MediaTools.NumberedPath(Path.Combine("C:\\o", "v.mp4"), 2));
}

public class LocalizationTests
{
    [Fact]
    public void Arabic_and_english_have_the_same_keys_and_placeholders()
    {
        var en = Loc.Table("en"); var ar = Loc.Table("ar");
        Assert.Empty(en.Keys.Except(ar.Keys));
        Assert.Empty(ar.Keys.Except(en.Keys));
        foreach (var k in en.Keys)
            Assert.True(Regex.Matches(en[k], @"\{\d\}").Count == Regex.Matches(ar[k], @"\{\d\}").Count, k);
    }

    [Fact]
    public void Every_key_used_in_the_app_exists()
    {
        var src = Path.Combine(TestDir.Repo(), "src");
        var en = Loc.Table("en");
        var used = new HashSet<string>();
        foreach (var f in Directory.EnumerateFiles(src, "*.xaml", SearchOption.AllDirectories))
            foreach (Match m in Regex.Matches(File.ReadAllText(f), @"\{l:T ([a-z0-9._]+)\}")) used.Add(m.Groups[1].Value);
        foreach (var f in Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories))
            foreach (Match m in Regex.Matches(File.ReadAllText(f), @"Loc\.(?:T|F)\(""([a-z0-9._]+)""")) used.Add(m.Groups[1].Value);
        // keys built from enums and ids
        foreach (var e in Enum.GetNames<JobStatus>()) used.Add("status." + e);
        foreach (var e in Enum.GetNames<DownloadKind>()) used.Add("kind." + e);
        foreach (var e in Enum.GetNames<ErrorCode>()) used.Add("err." + e);
        foreach (var p in Platform.All.Where(p => p.Note is not null)) used.Add("note." + p.Id);
        var missing = used.Where(k => !k.EndsWith('.') && !en.ContainsKey(k)).Order().ToList();
        Assert.True(missing.Count == 0, "missing: " + string.Join(", ", missing));
        Assert.True(used.Count > 120); // guards the scan itself; the single-screen app (1.1) uses far fewer keys than 1.0
    }

    [Fact]
    public void Formats_sizes_in_both_languages()
    {
        Loc.SetLanguage("ar");
        Assert.True(Loc.IsRtl);
        Assert.Contains("م.ب", Fmt.Size(5 * 1024 * 1024));
        Assert.Equal(["5 صور", "4 صور وفيديو", "صورة ومقطعا فيديو", "صورتان", "12 صورة"], new[] { (5, 0), (4, 1), (1, 2), (2, 0), (12, 0) }.Select(n => Fmt.Items(n.Item1, n.Item2)));
        Loc.SetLanguage("en");
        Assert.Equal("≈ 5 MB", Fmt.Size(5 * 1024 * 1024, estimate: true));
        Assert.Equal(["5 photos", "4 photos, 1 video", "3 videos"], new[] { (5, 0), (4, 1), (0, 3) }.Select(n => Fmt.Items(n.Item1, n.Item2)));
    }
}
