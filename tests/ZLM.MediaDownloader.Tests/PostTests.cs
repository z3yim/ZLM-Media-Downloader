using System.Net;
using System.Text;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines;
using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.Tests;

/// <summary>Instagram photos, sets and mixed posts. The JSON has the shape yt-dlp 2026.12.12 gives for real public posts.</summary>
public sealed class PostTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("zlm-post").FullName;
    private string Temp => Path.Combine(_dir, "temp");
    private string Out => Path.Combine(_dir, "out");
    public void Dispose() => Directory.Delete(_dir, true);

    private const string Post = "https://www.instagram.com/p/DheN0iYALz7/";
    private static string Picture(string id, string kind) =>
        $"https://instagram.ffjr1-2.fna.fbcdn.net/v/{id}.jpg?efg={Uri.EscapeDataString(Convert.ToBase64String(Encoding.UTF8.GetBytes($$"""{"vencode_tag":"CAROUSEL_ITEM.xpidr.1080.sdr.{{kind}}.C3"}""")))}&oe=1";
    private const string Streams = """
        ,"formats":[{"format_id":"a","ext":"m4a","vcodec":"none","acodec":"mp4a.40.5"},{"format_id":"v","ext":"mp4","width":808,"height":1078,"vcodec":"vp09.00.31","acodec":"none"}]
        """;
    private static string Entry(string id, int n, bool video, bool streams = true) => $$"""
        {"id":"{{id}}","title":"Video by nfl","uploader":"NFL","extractor_key":"Instagram","webpage_url":"{{Post}}","playlist_index":{{n}},"thumbnail":"{{Picture(id, video ? "video_default_cover_frame" : "regular_photo")}}"{{(video && streams ? Streams : ",\"formats\":[]")}}}
        """;
    private static string Mixed => $$"""{"_type":"playlist","id":"DheN0iYALz7","title":"Post by nfl","description":"\ntouchdowns for the holidays\nmore","uploader":"NFL","extractor_key":"Instagram","webpage_url":"{{Post}}","entries":[{{Entry("one", 1, false)}},{{Entry("two", 2, true)}},null,{{Entry("four", 4, false)}}]}""";

    [Fact]
    public void A_mixed_post_is_a_set_of_photos_and_videos_in_its_order()
    {
        var p = MediaInfo.Parse(Mixed);
        Assert.False(p.IsPlaylist);
        Assert.Equal("touchdowns for the holidays", p.Title);
        Assert.Equal([(1, true), (2, false), (4, true)], p.Items.Select(i => (i.Item!.Value, i.IsPhoto)));
        Assert.All(p.Items, i => Assert.Equal(p.Title, i.Title));
        Assert.False(p.Items[0].MayHaveVideo || p.Items[0].MayHaveAudio);
        Assert.True(p.Items[1].MayHaveVideo && p.Items[1].MayHaveAudio);
        Assert.Equal("two", MediaInfo.Parse(p.Items[1].Json!).Id); // a download of this one starts from its own JSON
    }

    [Fact]
    public void A_photo_is_a_photo_and_a_video_without_streams_is_not()
    {
        Assert.True(MediaInfo.Parse(Entry("one", 1, false)).IsPhoto);
        Assert.False(MediaInfo.Parse(Entry("two", 1, true)).IsPhoto);
        Assert.False(MediaInfo.Parse(Entry("two", 1, true, streams: false)).IsPhoto); // else its cover would be saved as if it were the post
        Assert.False(MediaInfo.Parse(Entry("one", 1, false).Replace("\"Instagram\"", "\"Facebook\"")).IsPhoto);
        Assert.True(MediaInfo.Parse("""{"_type":"playlist","id":"x","extractor_key":"Youtube","entries":[{"id":"a","url":"https://y/a"}]}""").IsPlaylist);
    }

    [Fact]
    public void Only_Instagram_links_accept_media_without_streams_and_an_item_is_asked_for_by_number()
    {
        var engines = new EngineLocations("yt-dlp.exe", null, null, _dir, null);
        Assert.Contains("--ignore-no-formats-error", YtDlpArguments.ForAnalyze(Post, engines));
        foreach (var other in new[] { "https://www.youtube.com/watch?v=dQw4w9WgXcQ", "https://notinstagram.com/p/x/" }) Assert.DoesNotContain("--ignore-no-formats-error", YtDlpArguments.ForAnalyze(other, engines));
        var a = YtDlpArguments.ForDownload(new DownloadRequest { Url = Post, OutputDirectory = Out, Item = 2 }, engines).ToList();
        Assert.Equal("2", a[a.IndexOf("--playlist-items") + 1]);
        Assert.DoesNotContain("--playlist-items", YtDlpArguments.ForDownload(new DownloadRequest { Url = Post, OutputDirectory = Out }, engines));
    }

    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4];
    private DownloadRequest Photo(int n, string url) => new() { Url = Post, OutputDirectory = Out, Kind = DownloadKind.Photo, Item = n, PhotoUrl = url, OutputTemplate = $"{n:00}.%(ext)s" };
    private DownloadRequest Video(int n) => new() { Url = Post, OutputDirectory = Out, Item = n, OutputTemplate = $"{n:00}.%(ext)s" };
    private PostDownloader Downloader(Func<string, HttpContent?> answer, DownloadRunner? video = null, Func<Task<MediaInfo>>? read = null) =>
        new(video ?? ((_, _, _, _, _) => throw new InvalidOperationException("no video here")), (_, _) => read?.Invoke() ?? throw new AnalyzeException(ErrorCode.Unavailable, "gone"), _ => new HttpClient(new Recorder(answer)), Temp);
    private static Task<DownloadOutcome> Run(PostDownloader d, DownloadRequest r, IProgress<DownloadProgress>? p = null) => d.RunAsync(r, p ?? new InlineProgress<DownloadProgress>(_ => { }), _ => { }, _ => { }, CancellationToken.None);

    [Fact]
    public async Task A_photo_is_saved_as_it_came_and_never_over_another_file()
    {
        Directory.CreateDirectory(Out);
        File.WriteAllText(Path.Combine(Out, "01.jpg"), "the user's own");
        var o = await Run(Downloader(_ => new ByteArrayContent(Jpeg)), Photo(1, Picture("one", "regular_photo")));
        Assert.True(o.Success);
        Assert.Equal(Path.Combine(Out, "01 (2).jpg"), Assert.Single(o.Files));
        Assert.Equal(Jpeg, File.ReadAllBytes(o.Files[0]));
        Assert.Equal("the user's own", File.ReadAllText(Path.Combine(Out, "01.jpg")));
    }

    [Theory]
    [InlineData("http://instagram.ffjr1-2.fna.fbcdn.net/a.jpg")]
    [InlineData("https://127.0.0.1/a.jpg")]
    [InlineData("https://evilfbcdn.net/a.jpg")]
    [InlineData("https://x.fbcdn.net.evil.example/a.jpg")]
    [InlineData("https://x.fbcdn.net:8443/a.jpg")]
    [InlineData("file:///C:/Windows/win.ini")]
    [InlineData(null)]
    public async Task A_photo_comes_only_from_the_sites_own_image_servers(string? url)
    {
        var asked = false;
        var o = await Run(Downloader(_ => { asked = true; return new ByteArrayContent(Jpeg); }), Photo(1, url!));
        Assert.False(asked);
        Assert.Equal(ErrorCode.SiteChanged, o.Error);
        Assert.False(Directory.Exists(Out));
    }

    /// <summary>What HttpClient gives after it followed a redirect: the answer names the last address.</summary>
    private sealed class Redirected(string to) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Jpeg), RequestMessage = new HttpRequestMessage(HttpMethod.Get, to) });
    }

    [Fact]
    public async Task A_photo_that_redirects_to_another_site_is_not_saved()
    {
        var d = new PostDownloader((_, _, _, _, _) => throw new InvalidOperationException(), (_, _) => throw new InvalidOperationException(), _ => new HttpClient(new Redirected("https://example.org/a.jpg")), Temp);
        Assert.Equal(ErrorCode.SiteChanged, (await Run(d, Photo(1, Picture("one", "regular_photo")))).Error);
        Assert.False(Directory.Exists(Out));
    }

    [Fact]
    public async Task What_is_not_a_picture_is_not_saved()
    {
        var o = await Run(Downloader(_ => new StringContent("<html>log in</html>")), Photo(1, Picture("one", "regular_photo")));
        Assert.Equal(ErrorCode.SiteChanged, o.Error);
        Assert.False(Directory.Exists(Out));
        Assert.Equal(["png", "webp", null], new[] { "\u0089PNG0000", "RIFF0000WEBPVP8 ", "MZ0000000000000" }.Select(s => PostDownloader.Extension(Encoding.Latin1.GetBytes(s))));
    }

    [Fact]
    public async Task A_photo_link_that_ran_out_is_read_again_once()
    {
        var reads = 0;
        var d = Downloader(u => u.Contains("/new", StringComparison.Ordinal) ? new ByteArrayContent(Jpeg) : null, read: () =>
        {
            reads++;
            return Task.FromResult(MediaInfo.Parse(Mixed.Replace("/v/", "/new/")));
        });
        var set = new DownloadRequest { Url = Post, OutputDirectory = Out, Kind = DownloadKind.Set, SetSize = 2, Set = [Photo(1, Picture("one", "regular_photo")), Photo(4, Picture("four", "regular_photo"))] };
        Assert.True((await Run(d, set)).Success);
        Assert.Equal(1, reads);
        Assert.Equal(["01.jpg", "04.jpg"], Directory.GetFiles(Out).Select(Path.GetFileName).Order());
    }

    /// <summary>Through the queue, as in the app: photo, video, photo; the second photo's connection drops, then only that one is fetched again.</summary>
    [Fact]
    public async Task A_set_goes_on_after_a_failure_and_a_retry_fetches_only_what_is_missing()
    {
        var (down, videos, asked) = (true, 0, new List<string>());
        var d = Downloader(u =>
        {
            asked.Add(u);
            return u.Contains("four", StringComparison.Ordinal) && down ? throw new HttpRequestException("dropped") : new ByteArrayContent([.. Jpeg, (byte)u.Length, u.Contains("four", StringComparison.Ordinal) ? (byte)4 : (byte)1]);
        }, (r, p, _, _, _) =>
        {
            videos++;
            p.Report(new DownloadProgress("downloading", 50, 100, false, 10, null, null));
            Directory.CreateDirectory(r.OutputDirectory);
            File.WriteAllText(Path.Combine(r.OutputDirectory, "02.mp4"), "video");
            return Task.FromResult(new DownloadOutcome(0, [Path.Combine(r.OutputDirectory, "02.mp4")], ErrorCode.None, null));
        });
        var seen = new List<(double, int)>();
        var q = new DownloadQueue((r, p, s, l, ct) => d.RunAsync(r, new InlineProgress<DownloadProgress>(x => { seen.Add((x.Percent ?? -1, x.ItemsDone ?? -1)); p.Report(x); }), s, l, ct), new MemoryJobStore(), () => new AppSettings { AutoRetries = 0 });
        async Task<DownloadJob> Do(DownloadRequest r)
        {
            var end = new TaskCompletionSource();
            void On(DownloadJob _) => end.TrySetResult();
            q.JobFinished += On;
            var j = q.Enqueue(r);
            await end.Task.WaitAsync(TimeSpan.FromSeconds(20));
            q.JobFinished -= On;
            return j;
        }
        var first = await Do(new DownloadRequest { Url = Post, OutputDirectory = Out, Kind = DownloadKind.Set, SetSize = 3, Set = [Photo(1, Picture("one", "regular_photo")), Video(2), Photo(4, Picture("four", "regular_photo"))] });
        Assert.Equal((JobStatus.Failed, ErrorCode.Network, FailStage.Set), (first.Status, first.Error, first.FailedAt));
        Assert.Equal([4], first.Request.Set.Select(i => i.Item!.Value));
        Assert.Equal(["01.jpg", "02.mp4"], Directory.GetFiles(Out).Select(Path.GetFileName).Order());
        Assert.Equal(seen.Select(x => x.Item1).Order(), seen.Select(x => x.Item1)); // the bar never goes back
        Assert.Equal(2, seen.Max(x => x.Item2));

        down = false;
        asked.Clear();
        var second = await Do(first.Request);
        Assert.Equal((JobStatus.Completed, Out), (second.Status, second.OutputPath));
        Assert.Contains("four", Assert.Single(asked));
        Assert.Equal(1, videos);
        Assert.Equal(["01.jpg", "02.mp4", "04.jpg"], Directory.GetFiles(Out).Select(Path.GetFileName).Order());
        Assert.False(Directory.Exists(Temp) && Directory.GetFiles(Temp, "*", SearchOption.AllDirectories).Length > 0);
    }

    [Fact]
    public async Task A_full_disk_or_a_locked_folder_ends_the_set_at_once()
    {
        var n = 0;
        var d = Downloader(_ => null, (_, _, _, _, _) => { n++; return Task.FromResult(new DownloadOutcome(1, [], ErrorCode.DiskFull, "full")); });
        var o = await Run(d, new DownloadRequest { Url = Post, OutputDirectory = Out, Kind = DownloadKind.Set, SetSize = 3, Set = [Video(1), Video(2), Video(3)] });
        Assert.Equal((1, 3, ErrorCode.DiskFull), (n, o.Left!.Count, o.Error));
    }

    [Theory]
    [InlineData("a/b\\c:d*?\"<>|", "a b c d")]
    [InlineData("..\\..\\Windows", ".. .. Windows")]
    [InlineData("the end...", "the end")]
    [InlineData("???", "Instagram")]
    public void A_title_becomes_a_name_Windows_accepts(string title, string name) => Assert.Equal(name, PostDownloader.SafeName(title));

    [Fact]
    public void A_long_title_is_cut_between_characters()
    {
        var s = PostDownloader.SafeName(new string('a', 79) + "🎄🎄");
        Assert.Equal(79, s.Length);
    }
}
