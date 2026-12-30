using System.Net;
using System.Security.Cryptography;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines;
using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.Tests;

/// <summary>The thumbnail of a YouTube video, on its own.</summary>
public sealed class ThumbnailTests : IDisposable
{
    private const string Id = "LXb3EKWsInQ";
    private readonly string _dir = Directory.CreateTempSubdirectory("zlm-thumb").FullName;
    private string Out => Path.Combine(_dir, "out");
    public void Dispose() => Directory.Delete(_dir, true);

    /// <summary>A file with a JPEG's frame: camera notes, the size, some content, the end.</summary>
    private static byte[] Jpeg(int w, int h, int content = 40, bool whole = true) =>
        [0xFF, 0xD8, 0xFF, 0xE0, 0, 4, 1, 2, 0xFF, 0xC0, 0, 11, 8, (byte)(h >> 8), (byte)h, (byte)(w >> 8), (byte)w, 1, 1, 0x11, 0, 0xFF, 0xDA, .. new byte[content], .. whole ? new byte[] { 0xFF, 0xD9 } : [7, 7]];
    private static byte[] Webp(int w, int h) =>
        [.. "RIFF"u8, 22, 0, 0, 0, .. "WEBPVP8X"u8, 10, 0, 0, 0, 0, 0, 0, 0, (byte)(w - 1), (byte)((w - 1) >> 8), 0, (byte)(h - 1), (byte)((h - 1) >> 8), 0];

    /// <summary>YouTube's image server: what it has by name; anything else is 404 with a grey 120×90 picture, as in reality.</summary>
    private sealed class Server(Dictionary<string, Func<byte[]>> has) : HttpMessageHandler
    {
        public List<string> Asked { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var name = r.RequestUri!.Segments[^1];
            lock (Asked) Asked.Add(name);
            return Task.FromResult(has.TryGetValue(name, out var b)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(b()), RequestMessage = r }
                : new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new ByteArrayContent(Jpeg(120, 90)), RequestMessage = r });
        }
    }

    private static Dictionary<string, Func<byte[]>> Has(params (string Name, byte[] Bytes)[] all) => all.ToDictionary(x => x.Name, x => (Func<byte[]>)(() => x.Bytes));
    private DownloadRequest Ask(string? known = null) => new() { Url = $"https://youtu.be/{Id}", OutputDirectory = Out, Kind = DownloadKind.Thumbnail, PhotoUrl = known, OutputTemplate = "Title.%(ext)s" };
    private Task<DownloadOutcome> Save(HttpMessageHandler s, DownloadRequest r) =>
        new PostDownloader((_, _, _, _, _) => throw new InvalidOperationException("no engine"), (_, _) => throw new InvalidOperationException("no reading"), _ => new HttpClient(s, false), Path.Combine(_dir, "temp"))
            .RunAsync(r, new InlineProgress<DownloadProgress>(_ => { }), _ => { }, _ => { }, CancellationToken.None);

    [Fact]
    public async Task The_largest_real_picture_wins_whatever_its_name_says()
    {
        var s = new Server(Has(("maxresdefault.jpg", Jpeg(1278, 720)), ("hq720.jpg", Jpeg(1280, 720)), ("hq720.webp", Webp(1280, 720)), ("uhddefault.webp", Webp(3840, 2160))));
        var listed = $$"""{"thumbnails":[{"url":"https://i.ytimg.com/vi_webp/{{Id}}/uhddefault.webp","width":3840,"height":2160},{"url":"https://i.ytimg.com/vi/{{Id}}/hqdefault.jpg?sqp=x","width":336,"height":188},{"url":"https://example.org/vi/{{Id}}/maxresdefault.jpg"},{"url":"https://i.ytimg.com/vi/aaaaaaaaaaa/maxresdefault.jpg"}]}""";
        using var http = new HttpClient(s);
        var with = await YouTubePicture.FindAsync(Id, listed, http, default);
        Assert.Equal((3840, 2160), (with[0].Width, with[0].Height));
        Assert.Equal(7, s.Asked.Count); // the six names and the one that may be larger; nothing else on the list
        var without = await YouTubePicture.FindAsync(Id, null, http, default);
        Assert.EndsWith("/hq720.jpg", without[0].Url); // two pixels more than "maxres", and the format every program opens
    }

    [Fact]
    public async Task A_Short_keeps_its_upright_picture_and_an_old_video_its_small_one()
    {
        using var upright = new HttpClient(new Server(Has(("oardefault.jpg", Jpeg(1080, 1920)), ("maxresdefault.jpg", Jpeg(1280, 720)))));
        Assert.Equal(1920, (await YouTubePicture.FindAsync(Id, null, upright, default))[0].Height);
        using var old = new HttpClient(new Server(Has(("hqdefault.jpg", Jpeg(480, 360)), ("mqdefault.jpg", Jpeg(320, 180)))));
        Assert.Equal(480, (await YouTubePicture.FindAsync(Id, null, old, default))[0].Width);
        using var none = new HttpClient(new Server([]));
        Assert.Empty(await YouTubePicture.FindAsync(Id, null, none, default));
    }

    [Fact]
    public async Task It_is_saved_byte_for_byte_under_the_title_and_never_over_another_file()
    {
        Directory.CreateDirectory(Out);
        File.WriteAllText(Path.Combine(Out, "Title.jpg"), "the user's own");
        var picture = Jpeg(1280, 720, 5000);
        var o = await Save(new Server(Has(("hq720.jpg", picture))), Ask());
        Assert.Equal(Path.Combine(Out, "Title (2).jpg"), Assert.Single(o.Files));
        Assert.Equal(SHA256.HashData(picture), SHA256.HashData(File.ReadAllBytes(o.Files[0])));
        Assert.Equal("the user's own", File.ReadAllText(Path.Combine(Out, "Title.jpg")));
        Assert.EndsWith(".webp", Assert.Single((await Save(new Server(Has(("maxresdefault.webp", Webp(1920, 1080)), ("hq720.jpg", picture))), Ask())).Files));
        Assert.Empty(Directory.GetFileSystemEntries(Path.Combine(_dir, "temp")));
    }

    [Fact]
    public async Task A_damaged_picture_gives_way_to_the_next_best_one()
    {
        var o = await Save(new Server(Has(("maxresdefault.jpg", Jpeg(1920, 1080, whole: false)), ("hq720.jpg", Jpeg(1280, 720)))), Ask($"https://i.ytimg.com/vi/{Id}/maxresdefault.jpg"));
        Assert.True(o.Success);
        Assert.Equal((1280, 720), YouTubePicture.SizeOf(File.ReadAllBytes(o.Files[0])));
    }

    private sealed class Cut : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream s, TransportContext? c) => throw new IOException("cut");
        protected override Task<Stream> CreateContentReadStreamAsync() => throw new IOException("cut");
        protected override bool TryComputeLength(out long length) { length = 9; return true; }
    }
    private sealed class Drops(HttpMessageHandler then) : DelegatingHandler(then)
    {
        public bool Down = true;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            Down ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new Cut(), RequestMessage = r } : await base.SendAsync(r, ct);
    }

    [Fact]
    public async Task A_dropped_connection_saves_nothing_and_a_retry_brings_the_best()
    {
        var net = new Drops(new Server(Has(("hq720.jpg", Jpeg(1280, 720)), ("hqdefault.jpg", Jpeg(480, 360)))));
        Assert.Equal(ErrorCode.Network, (await Save(net, Ask($"https://i.ytimg.com/vi/{Id}/hq720.jpg"))).Error);
        Assert.False(Directory.Exists(Out));
        net.Down = false;
        Assert.Equal((1280, 720), YouTubePicture.SizeOf(File.ReadAllBytes((await Save(net, Ask())).Files[0])));
    }

    private sealed class Busy(string name, int times, HttpMessageHandler then) : DelegatingHandler(then)
    {
        private int _left = times;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct) =>
            r.RequestUri!.Segments[^1] == name && Interlocked.Decrement(ref _left) >= 0 ? Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { RequestMessage = r }) : base.SendAsync(r, ct);
    }

    [Fact]
    public async Task A_smaller_picture_is_never_given_because_the_best_one_did_not_answer()
    {
        Server Both() => new(Has(("maxresdefault.jpg", Jpeg(1920, 1080)), ("hq720.jpg", Jpeg(1280, 720))));
        using var once = new HttpClient(new Busy("maxresdefault.jpg", 1, Both()));
        Assert.Equal(1920, (await YouTubePicture.FindAsync(Id, null, once, default))[0].Width);
        Assert.Equal(ErrorCode.Network, (await Save(new Busy("maxresdefault.jpg", 9, Both()), Ask())).Error);
    }

    [Fact]
    public async Task No_picture_says_so() => Assert.Equal(ErrorCode.Unavailable, (await Save(new Server([]), Ask())).Error);

    [Theory]
    [InlineData($"https://i.ytimg.com/vi/{Id}/maxresdefault.jpg", true)]
    [InlineData($"https://i9.ytimg.com/vi_webp/{Id}/hq720_custom_1.webp?sqp=x", true)]
    [InlineData($"http://i.ytimg.com/vi/{Id}/maxresdefault.jpg", false)]
    [InlineData($"https://i.ytimg.com:8443/vi/{Id}/maxresdefault.jpg", false)]
    [InlineData($"https://i.ytimg.com.evil.example/vi/{Id}/maxresdefault.jpg", false)]
    [InlineData($"https://user@i.ytimg.com/vi/{Id}/maxresdefault.jpg", false)]
    [InlineData("https://i.ytimg.com/vi/aaaaaaaaaaa/maxresdefault.jpg", false)]
    [InlineData($"https://i.ytimg.com/vi/{Id}/maxres1.jpg", false)]
    [InlineData($"https://i.ytimg.com/vi/{Id}/../aaaaaaaaaaa/maxresdefault.jpg", false)]
    public void Only_this_videos_picture_on_YouTubes_own_servers(string url, bool ok) => Assert.Equal(ok, YouTubePicture.IsOf(Id, new Uri(url)));

    [Theory]
    [InlineData("a: b/c?", "a b c")]
    [InlineData("con", "_con")]
    [InlineData("NUL.txt", "_NUL.txt")]
    [InlineData("Concert", "Concert")]
    [InlineData(" ... ", "id")]
    public void The_title_is_a_name_Windows_takes(string title, string name) => Assert.Equal(name, PostDownloader.SafeName(title, 100, "id"));

    /// <summary>The real servers (ZLM_IT=1): what is saved is the largest there is, and the same file the server sends.</summary>
    [Fact]
    public async Task Real_videos()
    {
        if (Environment.GetEnvironmentVariable("ZLM_IT") != "1") return;
        using var http = new HttpClient();
        var d = new PostDownloader((_, _, _, _, _) => throw new InvalidOperationException(), (_, _) => throw new InvalidOperationException(), _ => http, Path.Combine(_dir, "temp"));
        var report = new List<string>();
        foreach (var url in (Environment.GetEnvironmentVariable("ZLM_IT_THUMBS") ?? $"https://www.youtube.com/watch?v={Id}").Split(' '))
        {
            var id = YtDlpClient.YouTubeId(url)!;
            var all = await YouTubePicture.FindAsync(id, null, http, default);
            var o = await d.RunAsync(new DownloadRequest { Url = url, OutputDirectory = Out, Kind = DownloadKind.Thumbnail, OutputTemplate = $"{id}.%(ext)s" }, new InlineProgress<DownloadProgress>(_ => { }), _ => { }, _ => { }, default);
            if (all.Count == 0) { Assert.Equal(ErrorCode.Unavailable, o.Error); report.Add($"{url} | none | {o.Error}"); continue; }
            var saved = File.ReadAllBytes(Assert.Single(o.Files));
            var (w, h) = YouTubePicture.SizeOf(saved)!.Value;
            Assert.Equal(all.Max(v => v.Pixels), (long)w * h);
            var same = SHA256.HashData(await http.GetByteArrayAsync(all[0].Url)).SequenceEqual(SHA256.HashData(saved));
            Assert.True(same);
            report.Add($"{url} | {w}x{h} | {Path.GetExtension(o.Files[0])} | {saved.Length} B | sha256 {Convert.ToHexStringLower(SHA256.HashData(saved))[..16]} = source | versions: {string.Join(", ", all.Select(v => $"{v.Url.Split('/')[^1]} {v.Width}x{v.Height}"))}");
        }
        if (Environment.GetEnvironmentVariable("ZLM_IT_REPORT") is { Length: > 0 } to) File.WriteAllLines(to, report);
    }
}
