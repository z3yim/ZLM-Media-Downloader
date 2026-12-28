using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines;
using ZLM.MediaDownloader.Engines.Engines;
using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.Tests;

/// <summary>Answers from memory and remembers every address asked for.</summary>
internal sealed class Recorder(Func<string, HttpContent?> answer) : HttpMessageHandler
{
    public List<string> Asked { get; } = [];
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
    {
        lock (Asked) Asked.Add(r.RequestUri!.AbsoluteUri);
        return Task.FromResult(answer(r.RequestUri!.AbsoluteUri) is { } c ? new HttpResponseMessage(HttpStatusCode.OK) { Content = c, RequestMessage = r } : new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = r });
    }
}

/// <summary>A body of the given length, made up as it is read, that counts what was read and can break half-way.</summary>
internal sealed class Counted(long length, long breakAt = -1) : Stream
{
    public long Taken { get; private set; }
    public override int Read(byte[] b, int o, int n)
    {
        if (breakAt >= 0 && Taken >= breakAt) throw new IOException("connection lost");
        n = (int)Math.Min(n, length - Taken);
        Array.Fill(b, (byte)'x', o, n);
        Taken += n;
        return n;
    }
    public override bool CanRead => true; public override bool CanSeek => false; public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException(); public override long Position { get => Taken; set { } }
    public override void Flush() { } public override long Seek(long o, SeekOrigin s) => 0; public override void SetLength(long v) { } public override void Write(byte[] b, int o, int n) { }
}

/// <summary>MD-H2: FFmpeg comes from a moving "latest" tag, so an older release must never count as an update.</summary>
public class FfmpegDowngradeTests
{
    private static string Asset => RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "ffmpeg-master-latest-winarm64-gpl.zip" : "ffmpeg-master-latest-win64-gpl.zip";
    private static string Url => $"https://github.com/yt-dlp/FFmpeg-Builds/releases/download/latest/{Asset}";

    internal static string Release(string sha, string published, long size = 10) => $$"""
        {"tag_name":"latest","assets":[{"name":"{{Asset}}","size":{{size}},"updated_at":"{{published}}","digest":"sha256:{{sha}}","browser_download_url":"{{Url}}"}]}
        """;

    private static (EngineManager E, Recorder R, AppPaths P) Make(string published)
    {
        var r = new Recorder(u => u.Contains("api.github.com", StringComparison.Ordinal) ? new StringContent(Release(new string('b', 64), published)) : new ByteArrayContent([1, 2, 3]));
        var p = new AppPaths(TestDir.New());
        var e = new EngineManager(p, new HttpClient(r));
        // installed: published 2026-12-10, built 20261210
        var cur = e.CurrentDir(EngineId.FFmpeg);
        Directory.CreateDirectory(cur);
        foreach (var f in new[] { "ffmpeg.exe", "ffprobe.exe" }) File.WriteAllText(Path.Combine(cur, f), "x");
        File.WriteAllText(Path.Combine(cur, "release.json"), $$"""{"Tag":"latest","AssetName":"{{Asset}}","Sha256":"{{new string('a', 64)}}","Published":"2026-12-10T00:00:00Z","Version":"N-130000-gabc-20261210"}""");
        return (e, r, p);
    }

    [Fact]
    public async Task An_older_release_is_not_offered()
    {
        var (e, _, _) = Make("2026-12-01T00:00:00Z");
        Assert.False((await e.GetStatusAsync(EngineId.FFmpeg, true, CancellationToken.None)).UpdateAvailable);
    }

    [Theory]
    [InlineData("2026-12-22T00:00:00Z")] // newer
    [InlineData("2026-12-10T00:00:00Z")] // the same day's release, another file: still offered
    public async Task A_newer_or_same_release_is_offered(string published)
    {
        var (e, _, _) = Make(published);
        Assert.True((await e.GetStatusAsync(EngineId.FFmpeg, true, CancellationToken.None)).UpdateAvailable);
    }

    [Fact]
    public async Task An_older_release_is_refused_before_it_is_downloaded()
    {
        var (e, r, p) = Make("2026-12-01T00:00:00Z");
        await Assert.ThrowsAsync<InvalidDataException>(() => e.InstallAsync(EngineId.FFmpeg, null, CancellationToken.None));
        Assert.DoesNotContain(Url, r.Asked);
        Assert.False(Directory.EnumerateFileSystemEntries(p.Temp).Any());
    }

    [Fact]
    public async Task The_newest_accepted_release_is_remembered_outside_current()
    {
        var (e, _, _) = Make("2026-12-15T00:00:00Z");
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(e.CurrentDir(EngineId.FFmpeg))!, "accepted.json"),
            """{"Tag":"latest","AssetName":"a","Sha256":"c","Published":"2026-12-20T00:00:00Z","Version":"N-130500-gdef-20261220"}""");
        Directory.Delete(e.CurrentDir(EngineId.FFmpeg), true); // lost or damaged: the floor stays
        Assert.False((await e.GetStatusAsync(EngineId.FFmpeg, true, CancellationToken.None)).UpdateAvailable);
        await Assert.ThrowsAsync<InvalidDataException>(() => e.InstallAsync(EngineId.FFmpeg, null, CancellationToken.None));
    }

    [Fact]
    public async Task Local_rollback_still_works()
    {
        var (e, _, _) = Make("2026-12-22T00:00:00Z");
        var prev = Path.Combine(Path.GetDirectoryName(e.CurrentDir(EngineId.FFmpeg))!, "previous");
        Directory.CreateDirectory(prev);
        foreach (var f in new[] { "ffmpeg.exe", "ffprobe.exe" }) File.WriteAllText(Path.Combine(prev, f), "old");
        File.WriteAllText(Path.Combine(prev, "release.json"), """{"Tag":"latest","AssetName":"a","Sha256":"d","Published":"2026-12-01T00:00:00Z","Version":"N-1-g1-20261201"}""");
        e.Rollback(EngineId.FFmpeg);
        Assert.Equal("old", File.ReadAllText(e.FfmpegPath));
        await e.RejectCurrentAsync(EngineId.FFmpeg, CancellationToken.None); // and back again
        Assert.Equal("x", File.ReadAllText(e.FfmpegPath));
    }

    [Fact]
    public async Task Yt_dlp_pinned_to_an_older_tag_is_still_installed_as_before()
    {
        var r = new Recorder(u => u.Contains("api.github.com", StringComparison.Ordinal)
            ? new StringContent($$"""{"tag_name":"2026.01.01","assets":[{"name":"yt-dlp.exe","size":1,"updated_at":"2026-01-01T00:00:00Z","digest":"sha256:{{new string('b', 64)}}","browser_download_url":"https://github.com/yt-dlp/yt-dlp/releases/download/2026.01.01/yt-dlp.exe"}]}""")
            : null);
        var e = new EngineManager(new AppPaths(TestDir.New()), new HttpClient(r)) { YtDlpPinnedTag = "2026.01.01" };
        Assert.True((await e.GetStatusAsync(EngineId.YtDlp, true, CancellationToken.None)).UpdateAvailable);
    }

#if !ZLM_BEFORE // new in 1.1.8: does not exist in 1.1.7
    [Theory]
    [InlineData("N-130574-gcd228d5f72-20261222", 2026, 12, 22)]
    [InlineData("n7.1-153-gaeb8631048-20250101", 2025, 1, 1)]
    public void The_build_date_is_read_from_the_version(string v, int y, int m, int d) => Assert.Equal(new DateOnly(y, m, d), EngineManager.BuildDate(v));

    [Theory]
    [InlineData("7.1")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("N-1-g1-2026x222")]
    public void A_version_without_a_date_blocks_nothing(string? v) => Assert.Null(EngineManager.BuildDate(v));

    /// <summary>
    /// The real FFmpeg build of the test data, packed as a release: an older build inside a newer-looking release is refused after
    /// it is unpacked, a newer one is installed and raises the floor. Real engines: only with ZLM_IT=1.
    /// </summary>
    [Fact]
    public async Task A_real_build_is_checked_by_its_own_version_date()
    {
        if (!EngineFixture.Enabled) return;
        var real = Path.Combine(TestDir.Repo(), ".testdata", "data", "engines", "ffmpeg", "current");
        if (!File.Exists(Path.Combine(real, "ffmpeg.exe"))) return;
        var zip = Path.Combine(TestDir.New(), Asset);
        using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
            foreach (var f in new[] { "ffmpeg.exe", "ffprobe.exe" }) z.CreateEntryFromFile(Path.Combine(real, f), "bin/" + f, CompressionLevel.NoCompression);
        string sha;
        await using (var s = File.OpenRead(zip)) sha = Convert.ToHexStringLower(await SHA256.HashDataAsync(s));
        var size = new FileInfo(zip).Length;
        var builtVersion = await new EngineManager(new AppPaths(TestDir.New()), new HttpClient()).ReadVersionAsync(EngineId.FFmpeg, real, CancellationToken.None);
        var built = EngineManager.BuildDate(builtVersion)!.Value;

        EngineManager Engine(out string dir)
        {
            var r = new Recorder(u => u.Contains("api.github.com", StringComparison.Ordinal) ? new StringContent(Release(sha, "2026-12-30T00:00:00Z", size)) : new StreamContent(File.OpenRead(zip)));
            var p = new AppPaths(TestDir.New());
            dir = Path.Combine(p.Engines, "ffmpeg");
            Directory.CreateDirectory(dir);
            return new EngineManager(p, new HttpClient(r));
        }
        string Floor(DateOnly d) => $$"""{"Tag":"latest","AssetName":"a","Sha256":"c","Published":"2026-12-01T00:00:00Z","Version":"N-1-g1-{{d:yyyyMMdd}}"}""";

        var older = Engine(out var dir1);
        File.WriteAllText(Path.Combine(dir1, "accepted.json"), Floor(built.AddDays(3))); // this PC already had a later build
        await Assert.ThrowsAsync<InvalidDataException>(() => older.InstallAsync(EngineId.FFmpeg, null, CancellationToken.None));
        Assert.False(older.IsReady(EngineId.FFmpeg));

        var newer = Engine(out var dir2);
        File.WriteAllText(Path.Combine(dir2, "accepted.json"), Floor(built.AddDays(-3)));
        var installed = await newer.InstallAsync(EngineId.FFmpeg, null, CancellationToken.None);
        Assert.Equal(builtVersion, installed.Version);
        Assert.Contains(builtVersion, File.ReadAllText(Path.Combine(dir2, "accepted.json")));
        EngineFixture.Report($"MD-H2 real build {builtVersion}: older refused after unpack, newer installed, floor raised");
    }
#endif
}

/// <summary>F-620649955e: an app update stops at its published size, and nothing half-downloaded stays.</summary>
public class UpdateDownloadLimitTests
{
    private static AppRelease Rel(long size) => new(new Version(9, 0, 0), "v9.0.0", "ZLM-Media-Downloader-9.0.0-setup.exe",
        "https://github.com/z3yim/ZLM-Media-Downloader/releases/download/v9.0.0/ZLM-Media-Downloader-9.0.0-setup.exe", size, new string('a', 64), "", "",
        "https://github.com/z3yim/ZLM-Media-Downloader/releases/download/v9.0.0/ZLM-Media-Downloader-9.0.0-setup.exe.zlmsig");

    private static (UpdateService U, string Dir) Make(Stream installer, Stream? signature = null)
    {
        var r = new Recorder(u => u.EndsWith(".zlmsig", StringComparison.Ordinal) ? (signature is null ? new StringContent("t abc") : new StreamContent(signature)) : new StreamContent(installer));
        return (new UpdateService(new HttpClient(r), "z3yim/ZLM-Media-Downloader"), TestDir.New());
    }

    [Fact]
    public async Task A_body_larger_than_the_release_says_is_cut_off()
    {
        var body = new Counted(50_000_000); // no Content-Length
        var (u, dir) = Make(body);
        await Assert.ThrowsAsync<InvalidDataException>(() => u.DownloadAsync(Rel(1000), dir, null, CancellationToken.None));
        Assert.True(body.Taken < 1_000_000, $"read {body.Taken} bytes");
        Assert.Empty(Directory.EnumerateFiles(dir));
    }

    [Fact]
    public async Task A_release_larger_than_any_installer_is_not_downloaded()
    {
        var body = new Counted(10);
        var (u, dir) = Make(body);
        await Assert.ThrowsAsync<InvalidDataException>(() => u.DownloadAsync(Rel(600_000_000), dir, null, CancellationToken.None));
        Assert.Equal(0, body.Taken);
        Assert.Empty(Directory.EnumerateFiles(dir));
    }

    [Fact]
    public async Task A_huge_signature_is_cut_off()
    {
        var sig = new Counted(20_000_000);
        var (u, dir) = Make(new Counted(10), sig);
        await Assert.ThrowsAsync<InvalidDataException>(() => u.DownloadAsync(Rel(10), dir, null, CancellationToken.None));
        Assert.True(sig.Taken < 100_000, $"read {sig.Taken} bytes");
        Assert.Empty(Directory.EnumerateFiles(dir));
    }

    [Fact]
    public async Task An_interrupted_download_leaves_no_file()
    {
        var (u, dir) = Make(new Counted(5_000_000, breakAt: 1_000_000));
        await Assert.ThrowsAnyAsync<IOException>(() => u.DownloadAsync(Rel(5_000_000), dir, null, CancellationToken.None));
        Assert.Empty(Directory.EnumerateFiles(dir));
    }

    [Fact]
    public async Task A_cancelled_download_leaves_no_file()
    {
        using var cts = new CancellationTokenSource();
        var (u, dir) = Make(new Counted(5_000_000));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => u.DownloadAsync(Rel(5_000_000), dir, new SyncProgress(v => { if (v > 0.1) cts.Cancel(); }), cts.Token));
        Assert.Empty(Directory.EnumerateFiles(dir));
    }

    [Fact]
    public async Task A_normal_update_still_goes_as_far_as_its_signature_check()
    {
        var (u, dir) = Make(new Counted(1000));
        var e = await Assert.ThrowsAsync<InvalidDataException>(() => u.DownloadAsync(Rel(1000), dir, null, CancellationToken.None));
        Assert.Contains("SHA-256", e.Message); // read in full, then checked exactly as before (the made-up body has another hash)
        Assert.Empty(Directory.EnumerateFiles(dir));
    }

    private sealed class SyncProgress(Action<double> a) : IProgress<double> { public void Report(double v) => a(v); }
}

/// <summary>F-5a18bb6cc8: secrets never reach the log, whatever form the option takes; the command itself is unchanged.</summary>
public class LogRedactionTests
{
    [Theory]
    [InlineData("--video-password=hunter2")]
    [InlineData("--password=hunter2")]
    [InlineData("--video-pass", "hunter2")]
    [InlineData("--video-pass=hunter2")]
    [InlineData("--passw", "hunter2")]
    [InlineData("-p", "hunter2")]
    [InlineData("-phunter2")]
    [InlineData("-ip", "hunter2")]
    [InlineData("--ap-password", "hunter2")]
    [InlineData("--ap-password=hunter2")]
    [InlineData("--client-certificate-password", "hunter2")]
    [InlineData("--twofactor", "hunter2")]
    [InlineData("-2", "hunter2")]
    [InlineData("--add-header=Cookie: hunter2")]
    [InlineData("--add-headers", "Authorization: Bearer hunter2")]
    [InlineData("--add-headers=Cookie:hunter2")]
    [InlineData("--add-header", "Cookie: hunter2")]
    [InlineData("--cookies=C:\\hunter2.txt")]
    [InlineData("--proxy=http://u:hunter2@h:8080")]
    [InlineData("--proxy", "u:hunter2@h:8080")]
    [InlineData("--prox", "socks5://u:hunter2@h:1080")]
    public void Secret_options_are_masked_in_every_form(params string[] args)
    {
        var shown = string.Join(' ', YtDlpArguments.Redact([.. args, "--", "https://example.com/v"]));
        Assert.DoesNotContain("hunter2", shown);
        Assert.EndsWith("-- https://example.com/v", shown); // the link after them stays readable
    }

    [Fact]
    public void Ordinary_options_stay_readable()
    {
        string[] a = ["--paths", "C:\\out", "--print", "title", "--proxy", "http://h:8080", "--prefer-free-formats", "-f", "best", "--", "https://example.com/v"];
        Assert.Equal(a, YtDlpArguments.Redact(a));
    }

    [Fact]
    public void The_command_sent_to_yt_dlp_keeps_the_real_values()
    {
        var a = YtDlpArguments.ForDownload(new DownloadRequest { Url = "https://example.com/v", OutputDirectory = "C:\\out", Proxy = "u:hunter2@h:8080", VideoPassword = "hunter2" },
            new EngineLocations("yt-dlp.exe", null, null, null));
        Assert.Contains("u:hunter2@h:8080", a);
        Assert.Contains("hunter2", a);
    }

    [Theory]
    [InlineData("Proxy u:hunter2@h:8080 refused")]
    [InlineData("> yt-dlp --proxy user:hunter2@proxy.example:3128 -- https://x")]
    [InlineData("via \"u:hunter2@h:8080\"")]
    [InlineData("socks5h://u:hunter2@h:1080")]
    [InlineData("password=hunter2")]
    public void The_log_masks_proxy_credentials_with_or_without_a_scheme(string line) => Assert.DoesNotContain("hunter2", FileLog.Redact(line));

    [Theory]
    [InlineData("Download failed (youtube, Network): see someone@example.com at 12:30")]
    [InlineData("Engine FFmpeg installed latest sha256=abc")]
    public void Ordinary_log_lines_stay_as_they_are(string line) => Assert.Equal(line, FileLog.Redact(line));
}

#if !ZLM_BEFORE // ProxyHttp is new in 1.1.8 (F-7a7f152fe5, F-d25c5a1123)
/// <summary>Thumbnails go through the user's proxy, or not at all; and they stay small.</summary>
public class ThumbnailNetworkTests
{
    /// <summary>A local TCP server that records the first bytes of each connection and answers with <paramref name="reply"/>.</summary>
    private sealed class Listener : IDisposable
    {
        private readonly System.Net.Sockets.TcpListener _l = new(IPAddress.Loopback, 0);
        public List<byte[]> Seen { get; } = [];
        public int Port => ((IPEndPoint)_l.LocalEndpoint).Port;
        public Listener(Func<System.Net.Sockets.NetworkStream, List<byte>, Task> serve)
        {
            _l.Start();
            _ = Task.Run(async () =>
            {
                while (true)
                {
                    System.Net.Sockets.TcpClient c;
                    try { c = await _l.AcceptTcpClientAsync(); } catch (Exception) { return; }
                    _ = Task.Run(async () =>
                    {
                        using (c)
                        {
                            var got = new List<byte>();
                            try { await serve(c.GetStream(), got); } catch (Exception) { }
                            lock (Seen) Seen.Add([.. got]);
                        }
                    });
                }
            });
        }
        public void Dispose() => _l.Stop();
    }

    private static async Task<byte[]> Read(System.Net.Sockets.NetworkStream s, List<byte> got, int atLeast)
    {
        var buf = new byte[4096];
        while (got.Count < atLeast) { var n = await s.ReadAsync(buf); if (n == 0) break; got.AddRange(buf[..n]); }
        return [.. got];
    }

    private const string Ok = "HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\nok";

    private static Listener HttpProxy() => new(async (s, got) =>
    {
        var buf = new byte[4096];
        while (!System.Text.Encoding.ASCII.GetString([.. got]).Contains("\r\n\r\n")) { var n = await s.ReadAsync(buf); if (n == 0) return; got.AddRange(buf[..n]); }
        var head = System.Text.Encoding.ASCII.GetString([.. got]);
        var reply = head.Contains("Proxy-Authorization:", StringComparison.OrdinalIgnoreCase) || !head.Contains("pics.example.test/needs-auth")
            ? Ok : "HTTP/1.1 407 Proxy Authentication Required\r\nProxy-Authenticate: Basic realm=\"p\"\r\nContent-Length: 0\r\n\r\n";
        await s.WriteAsync(System.Text.Encoding.ASCII.GetBytes(reply));
        if (reply != Ok) { got.Clear(); while (!System.Text.Encoding.ASCII.GetString([.. got]).Contains("\r\n\r\n")) { var n = await s.ReadAsync(buf); if (n == 0) return; got.AddRange(buf[..n]); } await s.WriteAsync(System.Text.Encoding.ASCII.GetBytes(Ok)); }
    });

    [Theory]
    [InlineData("http://127.0.0.1:{0}")]
    [InlineData("127.0.0.1:{0}")] // no scheme: http, as yt-dlp reads it
    public async Task The_picture_is_asked_of_the_proxy(string proxy)
    {
        using var p = HttpProxy();
        using var c = ProxyHttp.Create(string.Format(proxy, p.Port), TimeSpan.FromSeconds(10));
        Assert.Equal("ok", await c.GetStringAsync("http://pics.example.test/a.jpg"));
        Assert.Contains("GET http://pics.example.test/a.jpg", System.Text.Encoding.ASCII.GetString(p.Seen.Single()));
    }

    [Fact]
    public async Task The_user_and_password_in_the_address_reach_the_proxy()
    {
        using var p = HttpProxy();
        using var c = ProxyHttp.Create($"http://me:p%40ss@127.0.0.1:{p.Port}", TimeSpan.FromSeconds(10));
        Assert.Equal("ok", await c.GetStringAsync("http://pics.example.test/needs-auth"));
        var auth = "Proxy-Authorization: Basic " + Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes("me:p@ss"));
        Assert.Contains(p.Seen, b => System.Text.Encoding.ASCII.GetString(b).Contains(auth));
    }

    [Theory]
    [InlineData("socks5")]
    [InlineData("socks5h")]
    public async Task Socks5_sends_the_host_name_to_the_proxy_with_the_credentials(string scheme)
    {
        using var p = new Listener(async (s, got) =>
        {
            await Read(s, got, 3);                       // greeting: version, methods
            await s.WriteAsync(new byte[] { 5, 2 });     // user name and password, please
            var n0 = got.Count;
            await Read(s, got, n0 + 2);
            var ulen = got[n0 + 1];
            await Read(s, got, n0 + 2 + ulen + 1);
            var plen = got[n0 + 2 + ulen];
            await Read(s, got, n0 + 3 + ulen + plen);
            await s.WriteAsync(new byte[] { 1, 0 });     // accepted
            await Read(s, got, got.Count + 5);           // the connect request; then the connection is dropped
        });
        using var c = ProxyHttp.Create($"{scheme}://me:secret@127.0.0.1:{p.Port}", TimeSpan.FromSeconds(10));
        await Assert.ThrowsAnyAsync<HttpRequestException>(() => c.GetStringAsync("http://pics.example.test/a.jpg"));
        var seen = System.Text.Encoding.ASCII.GetString(p.Seen.Single());
        Assert.Contains("me", seen);
        Assert.Contains("secret", seen);
        Assert.Contains("pics.example.test", seen); // the name, not an address looked up here
    }

    [Theory]
    [InlineData("http://127.0.0.1:{0}")]   // nothing listens there
    [InlineData("socks5://127.0.0.1:{0}")]
    [InlineData("https://127.0.0.1:{1}")]  // a proxy that does not speak TLS
    public async Task A_proxy_that_is_down_never_lets_the_picture_go_direct(string proxy)
    {
        using var direct = new Listener(async (s, got) => { await Read(s, got, 1); await s.WriteAsync(System.Text.Encoding.ASCII.GetBytes(Ok)); });
        using var plain = new Listener(async (s, got) => { await Read(s, got, 1); await s.WriteAsync("not tls"u8.ToArray()); });
        var free = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0); free.Start(); var dead = ((IPEndPoint)free.LocalEndpoint).Port; free.Stop();
        using var c = ProxyHttp.Create(string.Format(proxy, dead, plain.Port), TimeSpan.FromSeconds(10));
        await Assert.ThrowsAnyAsync<Exception>(() => c.GetStringAsync($"http://127.0.0.1:{direct.Port}/a.jpg"));
        await Task.Delay(200);
        Assert.Empty(direct.Seen);
    }

    [Theory]
    [InlineData("ftp://127.0.0.1:21")]
    [InlineData("http://")]
    [InlineData("::::")]
    public void An_unusable_proxy_is_refused_rather_than_skipped(string proxy) =>
        Assert.ThrowsAny<Exception>(() => ProxyHttp.Create(proxy, TimeSpan.FromSeconds(1)));

    [Fact]
    public async Task A_picture_without_a_length_is_cut_off_at_the_limit()
    {
        var body = new Counted(50_000_000);
        await Assert.ThrowsAsync<InvalidOperationException>(() => ProxyHttp.ReadCappedAsync(new StreamContent(body), 15_000_000, CancellationToken.None));
        Assert.True(body.Taken < 15_100_000, $"read {body.Taken}");
        var said = new ByteArrayContent(new byte[100]); said.Headers.ContentLength = 20_000_000;
        await Assert.ThrowsAsync<InvalidOperationException>(() => ProxyHttp.ReadCappedAsync(said, 15_000_000, CancellationToken.None));
        Assert.Equal(1000, (await ProxyHttp.ReadCappedAsync(new StreamContent(new Counted(1000)), 15_000_000, CancellationToken.None)).Length);
    }

    [Theory]
    [InlineData(1280, 720, true)]
    [InlineData(7680, 4320, true)]     // 8K: 33 MP
    [InlineData(10000, 10000, false)]  // 100 MP
    [InlineData(65535, 65535, false)]
    [InlineData(0, 10, false)]
    public void Only_thumbnail_sized_pictures_are_decoded(int w, int h, bool ok)
    {
        if (ok) ProxyHttp.CheckPixels(w, h);
        else Assert.Throws<InvalidOperationException>(() => ProxyHttp.CheckPixels(w, h));
    }
}
#endif
