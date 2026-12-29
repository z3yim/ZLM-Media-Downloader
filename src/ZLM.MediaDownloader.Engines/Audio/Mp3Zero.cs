using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace ZLM.MediaDownloader.Engines.Audio;

/// <summary>
/// The cleaning engine of ZLM Software's MP3zero 2.0.3, carried over: removes tags and embedded pictures from MP3, FLAC, WAV and
/// M4A files without encoding anything again. A parser says which bytes of the file stay, those are copied unchanged, and the
/// new file is read again: nothing left to remove and the same SHA-256 of the sound, or the original stays as it is.
/// What playback needs is kept: the Xing/LAME header frame, STREAMINFO and seek table, "fmt " and cue chunks, sample tables and edit lists.
/// </summary>
public static class Mp3Zero
{
    /// <param name="Removed">Bytes; 0 = there was nothing to remove and the file was not touched.</param>
    /// <param name="Audio">SHA-256 of the encoded sound and what describes it, the same before and after.</param>
    public sealed record Result(string Format, long Removed, string Audio);

    /// <summary>Cleans <paramref name="file"/> in its place, through a file in <paramref name="tempFolder"/> (same drive). Any exception: the file is as it was.</summary>
    public static Result Clean(string file, string tempFolder, CancellationToken ct = default)
    {
        var tmp = Path.Combine(tempFolder, Guid.NewGuid().ToString("N") + ".clean");
        try
        {
            Plan before;
            long size;
            using (var f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var src = new Source(f, ct);
                size = src.Size;
                before = Parse(src);
                if (before.IsWhole(size)) return new Result(before.Format, 0, before.Audio);
                using var o = new FileStream(tmp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
                before.Write(src, o);
                o.Flush(flushToDisk: true);
                var after = Parse(new Source(o, ct));
                if (after.Format != before.Format || !after.IsWhole(o.Length) || after.Audio != before.Audio) throw new InvalidDataException("The cleaned file did not pass its check.");
            }
            File.SetLastWriteTimeUtc(tmp, File.GetLastWriteTimeUtc(file));
            File.Move(tmp, file, overwrite: true);
            return new Result(before.Format, size - before.Size, before.Audio);
        }
        finally { try { File.Delete(tmp); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } } // held by a virus scanner: goes with the work folder
    }

    /// <summary>What <see cref="Clean"/> would do, without writing anything.</summary>
    public static Result Analyze(string file)
    {
        using var f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
        var src = new Source(f, default);
        var p = Parse(src);
        return new Result(p.Format, src.Size - p.Size, p.Audio);
    }

    private static InvalidDataException Bad(string what) => new(what);

    // ---- the file, the plan and the fingerprint ----

    /// <summary>Reads anywhere in the file; asking for bytes outside it is a damaged file.</summary>
    private sealed class Source(Stream s, CancellationToken ct)
    {
        public long Size { get; } = s.Length;
        private readonly byte[] _window = new byte[Math.Min(1 << 20, s.Length)];
        private long _at;
        private int _filled;

        public byte[] Read(long off, long n)
        {
            if (off < 0 || n < 0 || n > Size - off) throw Bad("The file is cut short.");
            var b = new byte[n];
            s.Position = off;
            s.ReadExactly(b);
            return b;
        }

        public string Id(long off) => Encoding.Latin1.GetString(Read(off, 4));

        /// <summary>For walking through frames: from a block kept in memory. Empty past the end.</summary>
        public ReadOnlySpan<byte> Peek(long off, int n)
        {
            if (off < 0 || off + n > Size) return [];
            if (off < _at || off + n > _at + _filled)
            {
                ct.ThrowIfCancellationRequested();
                s.Position = _at = off;
                _filled = s.ReadAtLeast(_window, (int)Math.Min(_window.Length, Size - off));
            }
            return _window.AsSpan((int)(off - _at), n);
        }

        public void Copy(long off, long n, Action<byte[], int> to)
        {
            var buf = new byte[(int)Math.Min(1 << 20, n)];
            s.Position = off;
            for (int k; n > 0; n -= k)
            {
                ct.ThrowIfCancellationRequested();
                s.ReadExactly(buf, 0, k = (int)Math.Min(buf.Length, n));
                to(buf, k);
            }
        }
    }

    /// <summary>The cleaned file as pieces: bytes of the source, bytes given here, or zeros.</summary>
    private sealed class Plan(string format) : IDisposable
    {
        private readonly List<(long Off, long N, byte[]? Bytes)> _parts = [];
        private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        public string Format { get; } = format;
        public string Audio { get; private set; } = "";
        /// <summary>Something that has to go was found.</summary>
        public bool Found { get; set; }
        public long Size => _parts.Sum(p => p.N);
        public bool IsWhole(long size) => !Found && _parts is [{ Bytes: null, Off: 0 } one] && one.N == size;

        public void Keep(long off, long n)
        {
            if (n <= 0) return;
            if (_parts.Count > 0 && _parts[^1] is { Bytes: null, Off: >= 0 } last && last.Off + last.N == off) _parts[^1] = last with { N = last.N + n };
            else _parts.Add((off, n, null));
        }
        public void Add(byte[] b) => _parts.Add((-1, b.Length, b));
        public void Zeros(long n) { if (n > 0) _parts.Add((-1, n, null)); }

        public void Hash(ReadOnlySpan<byte> b) => _hash.AppendData(b);
        public void Hash(Source s, long off, long n) { if (n > 0) s.Copy(off, n, (b, k) => _hash.AppendData(b, 0, k)); }
        public Plan Done() { Audio = Convert.ToHexStringLower(_hash.GetHashAndReset()); Dispose(); return this; }
        public void Dispose() => _hash.Dispose();

        public void Write(Source s, Stream to)
        {
            foreach (var (off, n, bytes) in _parts)
                if (bytes is not null) to.Write(bytes);
                else if (off >= 0) s.Copy(off, n, (b, k) => to.Write(b, 0, k));
                else for (var left = n; left > 0; left -= 65536) to.Write(new byte[Math.Min(65536, left)]);
        }
    }

    /// <summary>By what the file is, not by its name.</summary>
    private static Plan Parse(Source r)
    {
        if (r.Size < 12) throw Bad("Not an audio file.");
        var h = r.Read(0, 12);
        var id = Encoding.Latin1.GetString(h);
        if (id[4..8] == "ftyp") return M4a(r);
        if (id[..4] is "RIFF" or "RF64" or "BW64") return id[8..] == "WAVE" ? Wav(r) : throw Bad("Not a WAV file.");
        if (id[..4] == "fLaC") return Flac(r);
        if (id[..3] == "ID3") return SkipId3(r, null) is var at && at + 4 <= r.Size && r.Id(at) == "fLaC" ? Flac(r) : Mp3(r); // ID3 also precedes some FLAC files
        if (h[0] == 0xFF && (h[1] & 0xE0) == 0xE0) return Mp3(r);
        throw Bad("This kind of file cannot be cleaned.");
    }

    // ---- tags that any format may carry at its start or end ----

    /// <summary>The whole size of an ID3v2 tag at <paramref name="off"/>; 0 = none, -1 = a damaged one.</summary>
    private static long Id3(Source r, long end, long off)
    {
        if (end - off < 10) return 0;
        var b = r.Read(off, 10);
        if (!b.AsSpan().StartsWith("ID3"u8)) return 0;
        if (b[3] is < 2 or > 4 || b[4] == 0xFF || Syncsafe(b.AsSpan(6)) is not (>= 0 and var n)) return -1;
        n += b[3] == 4 && (b[5] & 0x10) != 0 ? 20 : 10;
        return n > end - off ? -1 : n;
    }

    /// <summary>A 4-byte number of 7 bits each; -1 = it is none.</summary>
    private static long Syncsafe(ReadOnlySpan<byte> b) =>
        ((b[0] | b[1] | b[2] | b[3]) & 0x80) != 0 ? -1 : b[0] << 21 | b[1] << 14 | b[2] << 7 | b[3];

    private static long SkipId3(Source r, Plan? p)
    {
        long at = 0;
        for (long n; (n = Id3(r, r.Size, at)) != 0; at += n)
        {
            if (n < 0) throw Bad("Damaged ID3 tag.");
            if (p is not null) p.Found = true;
        }
        return at;
    }

    /// <summary>The end of the sound: before any ID3v1 (and TAG+), APE, Lyrics3 and ID3v2.4 tags appended to it.</summary>
    private static long Tail(Source r, Plan p, long start, long end)
    {
        for (; ; p.Found = true)
        {
            var room = end - start;
            if (room >= 128 && r.Read(end - 128, 3).AsSpan().SequenceEqual("TAG"u8))
            {
                end -= 128;
                if (end - start >= 227 && r.Id(end - 227) == "TAG+") end -= 227;
                continue;
            }
            if (room >= 32)
            {
                var b = r.Read(end - 32, 32);
                if (b.AsSpan().StartsWith("APETAGEX"u8))
                {
                    uint version = BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(8)), flags = BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(20));
                    long n = BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(12));
                    if (version is not (1000 or 2000) || n < 32 || n > room || (flags & 1u << 29) != 0) throw Bad("Damaged APE tag.");
                    end -= n;
                    if ((flags & 1u << 31) == 0) continue;
                    if (end - 32 < start || !r.Read(end - 32, 8).AsSpan().SequenceEqual("APETAGEX"u8)) throw Bad("Damaged APE tag.");
                    end -= 32;
                    continue;
                }
                if (b.AsSpan(22).StartsWith("3DI"u8) && Syncsafe(b.AsSpan(28)) is >= 0 and var body && body + 20 <= room && Id3(r, end, end - body - 20) == body + 20)
                {
                    end -= body + 20;
                    continue;
                }
            }
            if (room >= 15 && Encoding.Latin1.GetString(r.Read(end - 15, 15)) is var l && l.EndsWith("LYRICS200", StringComparison.Ordinal))
            {
                if (!long.TryParse(l[..6], System.Globalization.NumberStyles.None, null, out var n) || n < 11 || n > room - 15
                    || !r.Read(end - 15 - n, 11).AsSpan().SequenceEqual("LYRICSBEGIN"u8)) throw Bad("Damaged Lyrics3 tag.");
                end -= 15 + n;
                continue;
            }
            if (room >= 9 && r.Read(end - 9, 9).AsSpan().SequenceEqual("LYRICSEND"u8))
            {
                var n = Math.Min(room, 5109);
                var at = r.Read(end - n, n).AsSpan().LastIndexOf("LYRICSBEGIN"u8);
                if (at < 0) throw Bad("Damaged Lyrics3 tag.");
                end = end - n + at;
                continue;
            }
            return end;
        }
    }

    // ---- MP3 ----

    private static readonly int[][] Rates = [[11025, 12000, 8000], [], [22050, 24000, 16000], [44100, 48000, 32000]];
    private static readonly int[][][] Bitrates =
    [
        [ // MPEG 1: layer I, II, III
            [0, 32, 64, 96, 128, 160, 192, 224, 256, 288, 320, 352, 384, 416, 448],
            [0, 32, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 384],
            [0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320],
        ],
        [ // MPEG 2 and 2.5
            [0, 32, 48, 56, 64, 80, 96, 112, 128, 144, 160, 176, 192, 224, 256],
            [0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160],
            [0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160],
        ],
    ];

    /// <summary>The length of the MPEG audio frame with this 4-byte header; 0 = no frame header (free-format frames are not recognised).</summary>
    private static long FrameLength(ReadOnlySpan<byte> b)
    {
        if (b.Length < 4 || b[0] != 0xFF || (b[1] & 0xE0) != 0xE0) return 0;
        int version = b[1] >> 3 & 3, layer = b[1] >> 1 & 3, bitrate = b[2] >> 4, rate = b[2] >> 2 & 3, pad = b[2] >> 1 & 1;
        if (version == 1 || layer == 0 || bitrate is 0 or 15 || rate == 3 || (b[3] & 3) == 2) return 0; // reserved values
        var later = version == 3 ? 0 : 1;
        var bps = Bitrates[later][3 - layer][bitrate] * 1000;
        var hz = Rates[version][rate];
        return layer == 3 ? (12 * bps / hz + pad) * 4 : (layer == 1 && later == 1 ? 72 : 144) * bps / hz + pad;
    }

    /// <summary>The length of the frame at <paramref name="off"/> when another frame, a tag or the end follows it; 0 = no frame there.</summary>
    private static long FrameAt(Source r, long off, long end)
    {
        var n = FrameLength(r.Peek(off, 4));
        if (n == 0 || off + n == end) return n;
        if (off + n > end) return end - off; // the last frame, cut short: still sound
        var next = r.Peek(off + n, 4);
        return FrameLength(next) != 0 || next.StartsWith("ID3"u8) || next.StartsWith("TAG"u8) ? n : 0;
    }

    /// <summary>
    /// Keeps the frames, with the Xing/Info/LAME header frame (encoder delay and padding for gapless playback, seek table), and
    /// removes the tags before, after and between them. Bytes that are neither stay as found.
    /// </summary>
    private static Plan Mp3(Source r)
    {
        var p = new Plan("MP3");
        p.Hash("MP3"u8);
        var start = SkipId3(r, p);
        var end = Tail(r, p, start, r.Size);
        var o = start;
        while (o < end && o < start + 65536 && FrameAt(r, o, end) == 0) o++;
        if (o >= end || o >= start + 65536) throw Bad("No MPEG audio frames.");
        var from = start;
        void Cut(long n)
        {
            p.Found = true;
            p.Keep(from, o - from);
            p.Hash(r, from, o - from);
            from = o += n;
        }
        while (o < end)
        {
            if (FrameAt(r, o, end) is > 0 and var n) o += n;
            else if (Id3(r, end, o) is > 0 and var tag) Cut(tag); // joined files
            else if (o + 128 <= end && r.Peek(o, 3).SequenceEqual("TAG"u8) && FrameLength(r.Peek(o + 128, 4)) != 0) Cut(128);
            else do o++; while (o < end && FrameAt(r, o, end) == 0);
        }
        p.Keep(from, end - from);
        p.Hash(r, from, end - from);
        return p.Done();
    }

    // ---- FLAC ----

    /// <summary>Keeps STREAMINFO, SEEKTABLE (its points count from the first frame) and the frames; every other block and any foreign tag goes.</summary>
    private static Plan Flac(Source r)
    {
        var p = new Plan("FLAC");
        p.Hash("FLAC"u8);
        var start = SkipId3(r, p);
        if (r.Id(start) != "fLaC") throw Bad("No FLAC marker.");
        var kept = new List<(byte Type, byte[] Body)>();
        var o = start + 4;
        for (var (i, last) = (0, false); !last; i++)
        {
            var h = r.Read(o, 4);
            var type = (byte)(h[0] & 0x7F);
            last = (h[0] & 0x80) != 0;
            var n = h[1] << 16 | h[2] << 8 | h[3];
            if (type == 127 || n > r.Size - o - 4 || (i == 0) != (type == 0) || type == 0 && n != 34) throw Bad("Damaged FLAC header.");
            if (type is 0 or 3) kept.Add((type, r.Read(o + 4, n)));
            else if (type != 1) p.Found = true; // 1 = padding: no tag
            o += 4 + n;
        }
        var end = Tail(r, p, o, r.Size);
        if (r.Read(o, 2) is not [0xFF, 0xF8 or 0xF9]) throw Bad("No FLAC audio frames.");
        var head = new MemoryStream();
        head.Write("fLaC"u8);
        foreach (var (type, body) in kept)
        {
            head.Write([(byte)(head.Length + 4 + body.Length == 4 + kept.Sum(k => 4 + k.Body.Length) ? type | 0x80 : type), (byte)(body.Length >> 16), (byte)(body.Length >> 8), (byte)body.Length]);
            head.Write(body);
            p.Hash([type]);
            p.Hash(body);
        }
        if (start == 0 && o == head.Length && end == r.Size) p.Keep(0, r.Size);
        else
        {
            p.Add(head.ToArray());
            p.Keep(o, end - o);
        }
        p.Hash(r, o, end - o);
        return p.Done();
    }

    // ---- WAV ----

    /// <summary>
    /// Keeps the format, the sound, the sample count of compressed formats, the RF64 sizes and the cue, playlist, sampler and
    /// instrument chunks; everything else (LIST, id3, bext, iXML, XMP, unknown ones) and whatever follows the RIFF data goes.
    /// </summary>
    private static Plan Wav(Source r)
    {
        var p = new Plan("WAV");
        p.Hash("WAV"u8);
        var h = r.Read(0, 12);
        var rf64 = !h.AsSpan().StartsWith("RIFF"u8);
        long riffEnd = BinaryPrimitives.ReadUInt32LittleEndian(h.AsSpan(4)) + 8L, bigData = -1, o = 12;
        var kept = new List<(string Id, long Off, long N)>();
        while (o + 8 <= r.Size)
        {
            var c = r.Read(o, 8);
            var id = Encoding.Latin1.GetString(c, 0, 4);
            long n = BinaryPrimitives.ReadUInt32LittleEndian(c.AsSpan(4));
            if (id == "ds64" && n < 24) throw Bad("Damaged ds64 chunk.");
            if (rf64 && id == "ds64")
            {
                var d = r.Read(o + 8, 24);
                riffEnd = BinaryPrimitives.ReadInt64LittleEndian(d) + 8;
                bigData = BinaryPrimitives.ReadInt64LittleEndian(d.AsSpan(8));
            }
            if (id == "data" && n == uint.MaxValue && bigData >= 0) n = bigData;
            var keep = id is "fmt " or "data" or "fact" or "ds64" or "cue " or "plst" or "smpl" or "inst";
            if (n > r.Size - o - 8)
            {
                if (keep) throw Bad($"The \"{id}\" chunk is cut short.");
                p.Found = true; // a damaged tag at the end: goes with the rest
                o = r.Size;
                break;
            }
            var total = Math.Min(8 + n + (n & 1), r.Size - o); // the last padding byte may be missing
            if (keep)
            {
                kept.Add((id, o, total));
                if (id != "ds64") { p.Hash(c.AsSpan(0, 4)); p.Hash(r, o + 8, n); }
            }
            else if (id is not ("JUNK" or "junk" or "PAD " or "FLLR" or "fllr" or "free")) p.Found = true;
            o += total;
            if (o >= riffEnd && kept.Exists(k => k.Id == "data")) break;
        }
        if (!kept.Exists(k => k.Id == "fmt ") || !kept.Exists(k => k.Id == "data")) throw Bad("No format or no sound in the WAV file.");
        if (o < r.Size) p.Found = true;
        var body = 4 + kept.Sum(k => k.N);
        var next = 12L;
        if (!p.Found && body + 8 == r.Size && (rf64 || riffEnd == r.Size) && kept.TrueForAll(k => (next += k.N) - k.N == k.Off)) p.Keep(0, r.Size);
        else
        {
            BinaryPrimitives.WriteUInt32LittleEndian(h.AsSpan(4), rf64 ? uint.MaxValue : (uint)body);
            p.Add(h);
            foreach (var (id, off, n) in kept)
            {
                if (id != "ds64") { p.Keep(off, n); continue; }
                var d = r.Read(off, n);
                BinaryPrimitives.WriteInt64LittleEndian(d.AsSpan(8), body); // the RIFF size changes with the file
                p.Add(d);
            }
        }
        return p.Done();
    }

    // ---- M4A ----

    private readonly record struct Box(string Type, long Off, long Header, long Size)
    {
        public long Body => Off + Header;
        public long End => Off + Size;
    }

    private const long TooLarge = 256 << 20;
    private const int TooDeep = 16;

    private static List<Box> Boxes(Source r, long off, long end)
    {
        var all = new List<Box>();
        while (off < end)
        {
            if (end - off < 8)
            {
                if (r.Read(off, end - off).AsSpan().ContainsAnyExcept((byte)0)) throw Bad("An MP4 box is cut short.");
                break; // some writers pad with zeros
            }
            var h = r.Read(off, 8);
            long size = BinaryPrimitives.ReadUInt32BigEndian(h), header = 8;
            if (size == 1) (header, size) = (16, BinaryPrimitives.ReadInt64BigEndian(r.Read(off + 8, 8)));
            else if (size == 0) size = end - off;
            if (size < header || size > end - off) throw Bad("Damaged MP4 box.");
            all.Add(new Box(Encoding.Latin1.GetString(h, 4, 4), off, header, size));
            off += size;
        }
        return all;
    }

    private static Box? Child(Source r, Box b, params ReadOnlySpan<string> path)
    {
        foreach (var name in path)
        {
            List<Box> kids;
            try { kids = Boxes(r, b.Body, b.End); } catch (InvalidDataException) { return null; }
            var at = kids.FindIndex(k => k.Type == name);
            if (at < 0) return null;
            b = kids[at];
        }
        return b;
    }

    /// <summary>A track: its chunks and how many bytes each has.</summary>
    private sealed record Track(string Handler, long Samples, long[] Chunks, long[] Sizes);

    private static Track ReadTrack(Source r, Box t)
    {
        var handler = Child(r, t, "mdia", "hdlr") is { } h && h.Size >= h.Header + 12 ? r.Id(h.Body + 8) : "";
        var stbl = Child(r, t, "mdia", "minf", "stbl") ?? throw Bad("A track without a sample table.");
        byte[]? Table(string name) => Child(r, stbl, name) is not { } b ? null : b.Size > TooLarge ? throw Bad("The sample table is too large.") : r.Read(b.Body, b.Size - b.Header);
        long U32(byte[] b, long at) => BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan((int)at));
        if (Child(r, stbl, "stz2") is not null) throw Bad("Compact sample sizes are not supported.");
        var small = Table("stco");
        var (co, stsc, stsz) = (small ?? Table("co64"), Table("stsc"), Table("stsz"));
        if (co is not { Length: >= 8 } || stsc is not { Length: >= 8 } || stsz is not { Length: >= 12 }) throw Bad("The sample table is not complete.");
        long count = U32(co, 4), width = small is null ? 8 : 4, same = U32(stsz, 4), samples = U32(stsz, 8), runs = U32(stsc, 4);
        if (8 + count * width > co.Length || 8 + runs * 12 > stsc.Length || same == 0 && 12 + samples * 4 > stsz.Length || (ulong)samples * (ulong)same > (ulong)r.Size) throw Bad("Damaged sample table.");
        long[] chunks = new long[count], sizes = new long[count];
        for (var i = 0; i < count; i++) chunks[i] = small is null ? BinaryPrimitives.ReadInt64BigEndian(co.AsSpan(8 + i * 8)) : U32(co, 8 + i * 4);
        long s = 0;
        for (long i = 0; i < runs; i++)
        {
            long first = U32(stsc, 8 + i * 12) - 1, per = U32(stsc, 12 + i * 12), last = i + 1 < runs ? U32(stsc, 8 + (i + 1) * 12) - 1 : count;
            if (first < 0 || last > count || first > last) throw Bad("Damaged sample table.");
            for (var c = first; c < last; c++)
            {
                if (per > samples - s) throw Bad("Damaged sample table.");
                if (same != 0) sizes[c] = per * same;
                else for (var k = s; k < s + per; k++) sizes[c] += U32(stsz, 12 + k * 4);
                s += per;
            }
        }
        return s == samples ? new Track(handler, samples, chunks, sizes) : throw Bad("Damaged sample table.");
    }

    /// <summary>
    /// Writes "moov" again with only the sound: no udta, meta and uuid boxes (iTunes tags, covers, chapters, XMP, place), no chapter
    /// or cover track (their bytes become zeros), no dates. Then the chunk offsets are moved, so they point at the same, unchanged sound.
    /// </summary>
    private static Plan M4a(Source r)
    {
        var p = new Plan("M4A");
        p.Hash("M4A"u8);
        var top = Boxes(r, 0, r.Size);
        if (top.Exists(b => b.Type is "moof" or "mfra" or "sidx" or "styp" or "ssix")) throw Bad("Fragmented MP4 is not supported.");
        var keep = top.FindAll(b => b.Type is "ftyp" or "mdat" or "moov");
        if (top.Exists(b => b.Type is not ("ftyp" or "mdat" or "moov" or "free" or "skip" or "wide"))) p.Found = true;
        if (keep.FindAll(b => b.Type == "moov") is not [var moov] || keep[0].Type != "ftyp") throw Bad("Damaged MP4 file.");

        var sound = new List<Track>();
        var holes = new List<(long From, long To)>();
        var body = new MemoryStream();
        var dated = false;
        foreach (var k in Boxes(r, moov.Body, moov.End))
        {
            if (k.Size > TooLarge) throw Bad("The MP4 header is too large.");
            switch (k.Type)
            {
                case "mvhd":
                    var x = r.Read(k.Off, k.Size);
                    dated |= ClearDates(x.AsSpan((int)k.Header));
                    body.Write(x);
                    break;
                case "iods": body.Write(r.Read(k.Off, k.Size)); break;
                case "mvex": throw Bad("Fragmented MP4 is not supported.");
                case "trak":
                    var t = ReadTrack(r, k);
                    if (t.Handler == "soun")
                    {
                        sound.Add(t);
                        body.Write(CopyTrack(r, k, p, ref dated, 0));
                        for (var i = 0; i < t.Chunks.Length; i++) p.Hash(r, InFile(t.Chunks[i], t.Sizes[i]), t.Sizes[i]);
                        break;
                    }
                    if (t.Handler == "vide" && t.Samples > 1) throw Bad("The file has a video in it.");
                    p.Found = true; // a cover, chapters, a timecode
                    for (var i = 0; i < t.Chunks.Length; i++) if (t.Sizes[i] > 0) holes.Add((t.Chunks[i], t.Chunks[i] + t.Sizes[i]));
                    break;
                case "free" or "skip": break;
                default: p.Found = true; break; // udta, meta, uuid, unknown ones
            }
        }
        if (sound.Count == 0) throw Bad("No sound in the file.");
        long InFile(long off, long n) => off >= 0 && n <= r.Size - off ? off : throw Bad("The sound lies outside the file.");

        var head = Wrap("moov", body.ToArray());
        var moved = new Dictionary<Box, long>(); // how far each part moves
        long pos = 0;
        foreach (var b in keep) { moved[b] = pos - b.Off; pos += b.Type == "moov" ? head.Length : b.Size; }
        foreach (var t in sound)
            for (var i = 0; i < t.Chunks.Length; i++)
            {
                long from = t.Chunks[i], to = from + t.Sizes[i];
                if (holes.Exists(h => from < h.To && to > h.From)) throw Bad("The cover and the sound share data.");
                var m = keep.FindIndex(b => b.Type == "mdat" && from >= b.Body && to <= b.End);
                t.Chunks[i] = m >= 0 ? from + moved[keep[m]] : throw Bad("The sound lies outside the media data.");
            }
        MoveChunks(head, sound);

        if (!p.Found && !dated && keep.Count == top.Count && head.Length == moov.Size) p.Keep(0, r.Size);
        else
        {
            holes.Sort();
            foreach (var b in keep)
            {
                if (b.Type == "moov") { p.Add(head); continue; }
                var o = b.Off;
                if (b.Type == "mdat")
                    foreach (var (from, to) in holes)
                        if (from >= o && to <= b.End) { p.Keep(o, from - o); p.Zeros(to - from); o = to; }
                p.Keep(o, b.End - o);
            }
        }
        return p.Done();
    }

    private static byte[] Wrap(string type, byte[] body)
    {
        var b = new byte[8 + body.Length];
        BinaryPrimitives.WriteUInt32BigEndian(b, (uint)b.Length);
        Encoding.Latin1.GetBytes(type, b.AsSpan(4));
        body.CopyTo(b, 8);
        return b;
    }

    /// <summary>How long the dates of an mvhd, tkhd or mdhd box are: 64-bit ones in version 1.</summary>
    private static int DatesLength(ReadOnlySpan<byte> box) => box.Length > 0 && box[0] == 1 ? 16 : 8;

    /// <summary>Sets creation and modification dates to zero; true = there were any.</summary>
    private static bool ClearDates(Span<byte> box)
    {
        var n = DatesLength(box);
        if (box.Length < 4 + n) return false;
        var any = box.Slice(4, n).ContainsAnyExcept((byte)0);
        box.Slice(4, n).Clear();
        return any;
    }

    /// <summary>A sound track without its udta, meta, uuid and tref boxes (tref points at the chapter track) and dates. What describes the sound goes into the fingerprint.</summary>
    private static byte[] CopyTrack(Source r, Box box, Plan p, ref bool dated, int depth)
    {
        if (depth > TooDeep) throw Bad("Boxes nested too deep.");
        var body = new MemoryStream();
        foreach (var k in Boxes(r, box.Body, box.End))
        {
            if (k.Type is "udta" or "meta" or "uuid") { p.Found = true; continue; }
            if (k.Type == "tref") continue;
            if (k.Type is "mdia" or "minf") { body.Write(CopyTrack(r, k, p, ref dated, depth + 1)); continue; }
            var x = r.Read(k.Off, k.Size);
            var inner = x.AsSpan((int)k.Header);
            if (k.Type is "tkhd" or "mdhd")
            {
                if (inner.Length < 4 + DatesLength(inner)) throw Bad($"Short {k.Type} box.");
                dated |= ClearDates(inner);
                p.Hash(inner[(4 + DatesLength(inner))..]);
            }
            else if (k.Type == "stbl")
                foreach (var name in new[] { "stsd", "stts", "ctts", "stsz" })
                    if (Child(r, k, name) is { } s) p.Hash(r.Read(s.Off, s.Size));
            body.Write(x);
        }
        return Wrap(box.Type, body.ToArray());
    }

    /// <summary>Writes the moved offsets into the chunk tables of the new "moov", its tracks in the same order.</summary>
    private static void MoveChunks(byte[] moov, List<Track> sound)
    {
        var r = new Source(new MemoryStream(moov), default);
        var tracks = Boxes(r, 8, moov.Length).FindAll(b => b.Type == "trak");
        foreach (var (box, t) in tracks.Zip(sound))
        {
            var small = Child(r, box, "mdia", "minf", "stbl", "stco");
            var at = (int)((small ?? Child(r, box, "mdia", "minf", "stbl", "co64") ?? throw Bad("No chunk table.")).Body + 8);
            foreach (var c in t.Chunks)
            {
                if (small is null) BinaryPrimitives.WriteInt64BigEndian(moov.AsSpan(at), c);
                else BinaryPrimitives.WriteUInt32BigEndian(moov.AsSpan(at), checked((uint)c));
                at += small is null ? 8 : 4;
            }
        }
    }
}
