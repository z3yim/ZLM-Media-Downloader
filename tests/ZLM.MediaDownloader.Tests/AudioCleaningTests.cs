using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines;
using ZLM.MediaDownloader.Engines.Audio;
using ZLM.MediaDownloader.Engines.Processes;
using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.Tests;

/// <summary>The MP3zero engine on files built here byte by byte, so what must stay is known exactly.</summary>
public class AudioCleaningTests
{
    private static byte[] Join(params byte[][] parts) => [.. parts.SelectMany(p => p)];
    private static byte[] Text(string s) => Encoding.Latin1.GetBytes(s);
    private static byte[] Be(uint v) { var b = new byte[4]; BinaryPrimitives.WriteUInt32BigEndian(b, v); return b; }
    private static byte[] Le(uint v) { var b = new byte[4]; BinaryPrimitives.WriteUInt32LittleEndian(b, v); return b; }

    // MP3: 128 kbps, 44.1 kHz: 417 bytes a frame
    private static readonly byte[] Frames = Join([.. Enumerable.Range(1, 6).Select(i => Join([0xFF, 0xFB, 0x90, 0x00], [.. Enumerable.Repeat((byte)i, 413)]))]);
    private static readonly byte[] Id3v2 = Join(Text("ID3"), [3, 0, 0, 0, 0, 0, 30], Text("TIT2"), Be(6), [0, 0, 0], Text("Title"), Text("APIC"), Be(4), [0, 0], Text("pic!"));
    private static readonly byte[] Id3v1 = Join(Text("TAG"), [.. Enumerable.Repeat((byte)'x', 125)]);

    private static byte[] Chunk(string id, byte[] body) => Join(Text(id), Le((uint)body.Length), body, new byte[body.Length & 1]);
    private static byte[] Wav(params byte[][] chunks) => Join(Text("RIFF"), Le((uint)(4 + chunks.Sum(c => c.Length))), Text("WAVE"), Join(chunks));
    private static readonly byte[] Fmt = Chunk("fmt ", new byte[16]), Data = Chunk("data", [1, 2, 3, 4, 5, 6]);

    private static byte[] Block(int type, byte[] body, bool last = false) => Join([(byte)(type | (last ? 0x80 : 0)), 0, 0, (byte)body.Length], body);
    private static readonly byte[] StreamInfo = [.. Enumerable.Repeat((byte)7, 34)], FlacFrames = [0xFF, 0xF8, 9, 9, 9, 9];

    private static byte[] Box(string type, params byte[][] body) { var b = Join(body); return Join(Be((uint)b.Length + 8), Text(type), b); }
    private static readonly byte[] Sound = Text("the sound itself");
    private static byte[] Track(string handler, uint at, uint size, uint date, params byte[][] more) => Box("trak", Join(more),
        Box("tkhd", new byte[4], Be(date), Be(date), new byte[72]),
        Box("mdia", Box("mdhd", new byte[4], Be(date), Be(date), new byte[12]), Box("hdlr", new byte[8], Text(handler), new byte[12]),
            Box("minf", Box("stbl", Box("stsd", new byte[8]), Box("stts", new byte[8]),
                Box("stsc", new byte[4], Be(1), Be(1), Be(1), Be(1)), Box("stsz", new byte[4], Be(size), Be(1)), Box("stco", new byte[4], Be(1), Be(at))))));

    /// <summary>moov before mdat, as sites deliver it, so the sound moves when the tags go.</summary>
    private static byte[] M4a(bool tagged)
    {
        var ftyp = Box("ftyp", Text("M4A "), new byte[4]);
        byte[] Moov(uint at) => tagged
            ? Box("moov", Box("mvhd", new byte[4], Be(5), Be(5), new byte[88]), Track("soun", at, (uint)Sound.Length, 5, Box("udta", Text("name")), Box("tref", new byte[12])),
                Track("vide", at + (uint)Sound.Length, 5, 0), Box("udta", Box("meta", new byte[4], Box("ilst", Text("a title")))))
            : Box("moov", Box("mvhd", new byte[100]), Track("soun", at, (uint)Sound.Length, 0));
        var free = tagged ? Box("free", new byte[30]) : [];
        var at = (uint)(ftyp.Length + Moov(0).Length + free.Length + 8);
        return Join(ftyp, Moov(at), free, Box("mdat", Sound, tagged ? Text("COVER") : new byte[5]), tagged ? Box("uuid", new byte[20]) : []);
    }

    public static TheoryData<string, byte[], byte[]> Files => new()
    {
        { "MP3", Join(Id3v2, Frames, Id3v1), Frames },
        { "MP3", Join(Id3v2, Frames, Id3v2, Frames, Id3v1, Frames), Join(Frames, Frames, Frames) },
        { "WAV", Wav(Fmt, Chunk("LIST", Text("INFOISFTxxxx")), Data, Chunk("id3 ", Id3v2)), Wav(Fmt, Data) },
        { "FLAC", Join(Id3v2, Text("fLaC"), Block(0, StreamInfo), Block(4, new byte[12]), Block(6, new byte[40]), Block(1, new byte[9], true), FlacFrames, Id3v1), Join(Text("fLaC"), Block(0, StreamInfo, true), FlacFrames) },
        { "M4A", M4a(true), M4a(false) },
    };

    [IsolatedTheory]
    [MemberData(nameof(Files))]
    public void Only_tags_and_pictures_go_and_the_sound_stays_byte_for_byte(string format, byte[] tagged, byte[] clean)
    {
        var dir = TestDir.New();
        var f = Path.Combine(dir, "صوت.x");
        File.WriteAllBytes(f, tagged);
        var time = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(f, time);

        var before = Mp3Zero.Analyze(f);
        Assert.Equal(new Mp3Zero.Result(format, tagged.Length - clean.Length, before.Audio), Mp3Zero.Clean(f, dir));
        Assert.Equal(clean, File.ReadAllBytes(f));
        Assert.Equal(time, File.GetLastWriteTimeUtc(f));
        Assert.Equal(new Mp3Zero.Result(format, 0, before.Audio), Mp3Zero.Clean(f, dir)); // nothing left: not written again
        Assert.Equal([f], Directory.GetFiles(dir));
    }

    [IsolatedFact]
    public void A_file_that_cannot_be_cleaned_stays_as_it_is()
    {
        var dir = TestDir.New();
        var f = Path.Combine(dir, "a.m4a");
        byte[][] bad = [[], new byte[50], Text("OggS and what follows it"), Join(Id3v2, new byte[3000]), Join([0xFF, 0xFB], new byte[90]), Wav(Fmt), M4a(true)[..^60],
            Join(Box("ftyp", new byte[8]), Box("moov", new byte[0]), Box("moof", new byte[0])), Join(Text("fLaC"), Block(0, StreamInfo))];
        foreach (var b in bad)
        {
            File.WriteAllBytes(f, b);
            Assert.ThrowsAny<Exception>(() => Mp3Zero.Clean(f, dir));
            Assert.Equal(b, File.ReadAllBytes(f));
            Assert.Equal([f], Directory.GetFiles(dir));
        }
        using var stop = new CancellationTokenSource();
        stop.Cancel();
        File.WriteAllBytes(f, Join(Id3v2, Frames));
        Assert.Throws<OperationCanceledException>(() => Mp3Zero.Clean(f, dir, stop.Token));
        Assert.Equal([f], Directory.GetFiles(dir));
    }

    [Fact]
    public void Tags_and_cover_are_not_even_fetched_for_audio_that_is_cleaned()
    {
        var eng = new EngineLocations("yt-dlp.exe", null, null, null);
        IReadOnlyList<string> Args(DownloadKind kind, bool clean) =>
            YtDlpArguments.ForDownload(new DownloadRequest { Url = "https://youtu.be/a", OutputDirectory = @"C:\o", Kind = kind, CleanAudio = clean }, eng);
        Assert.DoesNotContain(Args(DownloadKind.AudioOnly, true), a => a is "--embed-metadata" or "--embed-thumbnail" or "--convert-thumbnails" or "--write-thumbnail");
        Assert.Superset(new HashSet<string> { "--embed-metadata", "--embed-thumbnail" }, Args(DownloadKind.AudioOnly, false).ToHashSet());
        Assert.Equal(Args(DownloadKind.VideoAudio, false), Args(DownloadKind.VideoAudio, true)); // a video is not touched
    }

    [Fact]
    public void Cleaning_is_on_for_a_new_installation_and_an_update_changes_nothing()
    {
        var paths = new AppPaths(TestDir.New());
        Assert.True(new SettingsStore(paths).Load().Upgraded().CleanAudio);
        foreach (var version in new[] { 0, 3, 4 }) // files from before the switch existed
        {
            File.WriteAllText(paths.Settings, $$"""{ "UiVersion": {{version}}, "EmbedThumbnail": true }""");
            var s = new SettingsStore(paths).Load().Upgraded();
            Assert.False(s.CleanAudio);
            Assert.True(s is { EmbedMetadata: true, EmbedThumbnail: true });
        }
        foreach (var choice in new[] { true, false }) // kept over a restart, and handed to the download
        {
            var store = new SettingsStore(paths);
            store.Save(store.Load() with { CleanAudio = choice });
            var again = new SettingsStore(paths).Load().Upgraded();
            Assert.Equal((choice, choice), (again.CleanAudio, again.NewRequest("https://youtu.be/a").CleanAudio));
        }
    }

    [Fact]
    public async Task A_saved_file_that_was_not_cleaned_is_said_so()
    {
        var q = new DownloadQueue((_, _, _, _, _) => Task.FromResult(new DownloadOutcome(0, [@"C:\o\a.mp3"], ErrorCode.None, null) { NotCleaned = true }), new MemoryJobStore(), () => new AppSettings());
        var done = new TaskCompletionSource<DownloadJob>();
        q.JobFinished += j => done.TrySetResult(j);
        q.Enqueue(new DownloadRequest { Url = "https://youtu.be/a", OutputDirectory = @"C:\o", Kind = DownloadKind.AudioOnly });
        var job = await done.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal((JobStatus.Completed, true), (job.Status, job.NotCleaned));
    }
}

/// <summary>Real downloads (ZLM_IT=1): each link in each format with cleaning on and off at the same time, compared by FFmpeg and not by the engine itself.</summary>
[Collection("engines")]
public class AudioCleaningRealTests(EngineFixture fx)
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly string[] Technical = ["major_brand", "minor_version", "compatible_brands", "handler_name", "vendor_id", "language"];

    private async Task<string> Tool(string exe, params string[] args)
    {
        var (code, text, err) = await ProcessRunner.CaptureAsync(exe, args, Ct);
        Assert.True(code == 0, err);
        return text.Trim();
    }

    private async Task<(string[] Tags, string[] Kinds, string Format)> Probe(string f)
    {
        using var d = JsonDocument.Parse(await Tool(fx.Engines.FfprobePath, "-v", "error", "-show_format", "-show_streams", "-show_chapters", "-of", "json", "--", f));
        var streams = d.RootElement.GetProperty("streams").EnumerateArray().ToList();
        static IEnumerable<string> Tags(JsonElement e) => e.TryGetProperty("tags", out var t) ? t.EnumerateObject().Select(p => p.Name.ToLowerInvariant()).Except(Technical) : [];
        var a = streams.First(s => s.GetProperty("codec_type").GetString() == "audio");
        string S(string name) => a.TryGetProperty(name, out var v) ? v.ToString() : "";
        return ([.. Tags(d.RootElement.GetProperty("format")).Concat(streams.SelectMany(Tags)), .. d.RootElement.GetProperty("chapters").EnumerateArray().Select(_ => "chapter")],
            [.. streams.Select(s => s.GetProperty("codec_type").GetString()!)], $"{S("codec_name")} {S("sample_rate")} Hz {S("channels")} ch {S("bits_per_sample")} bit {S("duration")} s");
    }

    private async Task<double> Length(string f) => double.Parse(await Tool(fx.Engines.FfprobePath, "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", "--", f), System.Globalization.CultureInfo.InvariantCulture);

    private Task<string> Hash(string f, string codec) => Tool(fx.Engines.FfmpegPath, "-nostdin", "-v", "error", "-i", f, "-map", "0:a", "-c:a", codec, "-f", "streamhash", "-hash", "sha256", "-");

    [Theory]
    [InlineData("youtube", "https://www.youtube.com/watch?v=jNQXAC9IVRw")]
    [InlineData("tiktok", "https://www.tiktok.com/@nasa/video/7708867568920038669")]
    [InlineData("facebook", "https://www.facebook.com/facebook/videos/10153231379946729/")]
    [InlineData("instagram", "https://www.instagram.com/p/DheAOX4kUiw/", 2)]
    public async Task Audio_from_every_site_loses_its_tags_and_nothing_else(string site, string url, int? item = null)
    {
        if (!EngineFixture.Enabled) return;
        var root = Path.Combine(fx.Out, "clean-" + site + "-" + Guid.NewGuid().ToString("N")[..6]);
        // the sound of the video itself, as the video download has it: not a song the post uses
        var video = await fx.Client.DownloadAsync(fx.Req(url) with { Item = item, MaxHeight = null, OutputDirectory = Path.Combine(root, "video"), OutputTemplate = "%(id)s.%(ext)s" }, null, null, null, Ct);
        Assert.True(video.Success, $"{video.Error} {video.ErrorText}");
        var (sound, length) = (await Hash(video.Files[0], "copy"), await Length(video.Files[0]));
        foreach (var format in new[] { "mp3", "m4a", "flac", "wav" })
        {
            async Task<(string File, string Log)> Get(bool clean)
            {
                var log = new StringBuilder();
                var o = await fx.Client.DownloadAsync(fx.Req(url) with { Item = item, Kind = DownloadKind.AudioOnly, AudioFormat = format, CleanAudio = clean, OutputDirectory = Path.Combine(root, clean ? "on" : "off"), OutputTemplate = "%(id)s.%(ext)s" },
                    null, null, l => { lock (log) log.AppendLine(l); }, Ct);
                Assert.True(o.Success && !o.NotCleaned, $"{o.Error} {o.ErrorText}\n{log}");
                return (Assert.Single(o.Files), log.ToString());
            }
            var got = await Task.WhenAll(Get(true), Get(false));
            var ((on, onLog), (off, _)) = (got[0], got[1]);
            var (a, b) = (await Probe(on), await Probe(off));
            Assert.Equal(Path.GetFileName(off), Path.GetFileName(on));
            // of an MP3, FFprobe shows the name in the LAME header as a tag: playback needs that header, so MP3zero keeps it
            Assert.Empty(a.Tags.Except(format == "mp3" ? ["encoder"] : Array.Empty<string>()));
            Assert.Equal(["audio"], a.Kinds);
            Assert.Contains("title", b.Tags); // off: as before
            if (format != "wav" && site != "facebook") Assert.Contains("video", b.Kinds); // Facebook gives no cover for this one
            Assert.Equal(b.Format, a.Format);
            Assert.InRange(await Length(on), length - 0.3, length + 0.3);
            if (format == "m4a") Assert.Equal(sound, await Hash(on, "copy"));
            Assert.Equal(await Hash(off, "copy"), await Hash(on, "copy"));
            Assert.Equal(await Hash(off, "pcm_s32le"), await Hash(on, "pcm_s32le"));
            Assert.DoesNotMatch("--(embed|write)-(thumbnail|metadata)|Downloading video thumbnail", onLog); // not fetched only to be removed
            var id = url.TrimEnd('/').Split('/', '=')[^1];
            Assert.DoesNotContain(id, Encoding.Latin1.GetString(await File.ReadAllBytesAsync(on)));
            EngineFixture.Report($"CLEAN {site} {format}: {a.Format}; {new FileInfo(off).Length} -> {new FileInfo(on).Length} bytes; off: {b.Tags.Length} tags, {b.Kinds.Length - 1} picture; on: none; sound identical");
        }
    }

    [Fact]
    public async Task A_video_keeps_its_details_with_cleaning_on()
    {
        if (!EngineFixture.Enabled) return;
        async Task<(string[] Tags, string[] Kinds, string Format)> Get(bool clean)
        {
            var o = await fx.Client.DownloadAsync(fx.Req("https://www.facebook.com/facebook/videos/10153231379946729/") with { CleanAudio = clean, OutputTemplate = $"clean-video {clean} %(id)s.%(ext)s" }, null, null, null, Ct);
            Assert.True(o.Success && !o.NotCleaned, o.ErrorText);
            return await Probe(o.Files[0]);
        }
        var both = await Task.WhenAll(Get(true), Get(false));
        var (p, off) = (both[0], both[1]);
        Assert.Contains("title", p.Tags);
        Assert.Equal(off.Tags, p.Tags);
        Assert.Equal(off.Kinds, p.Kinds);
        EngineFixture.Report($"CLEAN video: {string.Join(",", p.Kinds)}; {p.Tags.Length} tags stay");
    }
}

/// <summary>Writes made-up or damaged media, so it runs only inside Windows Sandbox or a virtual machine (ZLM-SEC-012).</summary>
internal static class Isolation { public static string? Skip => Environment.GetEnvironmentVariable("ZLM_ISOLATED") == "1" ? null : "Isolated environment only (ZLM_ISOLATED=1)"; }
internal sealed class IsolatedFactAttribute : FactAttribute { public IsolatedFactAttribute() => Skip = Isolation.Skip; }
internal sealed class IsolatedTheoryAttribute : TheoryAttribute { public IsolatedTheoryAttribute() => Skip = Isolation.Skip; }
