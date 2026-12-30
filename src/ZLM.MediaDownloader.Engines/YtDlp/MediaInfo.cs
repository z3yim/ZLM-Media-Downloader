using System.Text.Json;

namespace ZLM.MediaDownloader.Engines.YtDlp;

public sealed record MediaFormat(string Id, string Ext, int? Width, int? Height, double? Fps, string? VCodec, string? ACodec,
    long? Size, bool SizeIsEstimate, double? Tbr, string? Note, string? DynamicRange, string? Language)
{
    public bool HasVideo => VCodec is not null and not "none";
    public bool HasAudio => ACodec is not null and not "none";
    /// <summary>H.264 video, which every player decodes (unlike AV1 and VP9).</summary>
    public bool IsH264 => VCodec is { } v && (v.StartsWith("avc1", StringComparison.Ordinal) || v.StartsWith("h264", StringComparison.Ordinal));
    /// <summary>The shorter side, as in "1080p": the same for a wide and an upright (1080×1920) video.</summary>
    public int? Lines => Width is > 0 && Height is > 0 ? Math.Min(Width.Value, Height.Value) : Height is > 0 ? Height : null;
    public bool Watermarked => Note?.Contains("watermark", StringComparison.OrdinalIgnoreCase) == true;
}

public sealed record PlaylistEntry(int Index, string Id, string? Title, string Url, double? Duration, string? Availability);

public sealed record MediaInfo(
    string Id, string Title, string? Uploader, string? Thumbnail, double? Duration, string WebpageUrl, string Extractor,
    bool IsPlaylist, IReadOnlyList<MediaFormat> Formats, IReadOnlyList<PlaylistEntry> Entries,
    IReadOnlyList<string> SubtitleLanguages, IReadOnlyList<string> AutoSubtitleLanguages, string? UploadDate, bool IsLive)
{
    public IEnumerable<int> Heights => Formats.Where(f => f.HasVideo && f.Lines is not null).Select(f => f.Lines!.Value).Distinct().OrderDescending();
    public IEnumerable<string> AudioLanguages => Formats.Where(f => f.HasAudio && !string.IsNullOrEmpty(f.Language)).Select(f => f.Language!).Distinct();
    public bool HasUnwatermarkedVideo => Formats.Any(f => f.HasVideo && !f.Watermarked);
    public bool HasWatermarkedVariant => Formats.Any(f => f.Watermarked);

    /// <summary>yt-dlp's own JSON for this media, so a download can start from it instead of reading the site again.</summary>
    public string? Json { get; init; }
    /// <summary>When <see cref="Json"/> was read; its stream links expire after a while.</summary>
    public DateTimeOffset ReadAt { get; init; } = DateTimeOffset.UtcNow;
    /// <summary>The browser profile whose cookies it was read with; null = without any account.</summary>
    public string? CookiesFrom { get; init; }
    /// <summary>The alternative engine that read it; null = yt-dlp.</summary>
    public string? Engine { get; init; }
    /// <summary>Read with the user's cookies: such JSON is never written to disk.</summary>
    public bool WithCookies => CookiesFrom is not null;
    /// <summary>A photo: <see cref="Thumbnail"/> is the photo itself, whole and in its largest size.</summary>
    public bool IsPhoto { get; init; }
    /// <summary>A YouTube video that could not be read: only its public thumbnail can be had.</summary>
    public bool IsPictureOnly { get; init; }
    /// <summary>An Instagram post with several photos or videos, in its order; empty for anything else.</summary>
    public IReadOnlyList<MediaInfo> Items { get; init; } = [];
    /// <summary>With an item of <see cref="Items"/>: its place in the post, from 1.</summary>
    public int? Item { get; init; }

    /// <summary>False only when the site clearly offers sound or photos alone (a TikTok photo post); unknown counts as yes.</summary>
    public bool MayHaveVideo => !IsPhoto && !IsPictureOnly && (Formats.Count == 0 || Formats.Any(f => f.VCodec != "none"));
    /// <summary>False only when every stream clearly has no sound.</summary>
    public bool MayHaveAudio => !IsPhoto && !IsPictureOnly && (Formats.Count == 0 || Formats.Any(f => f.ACodec != "none"));

    /// <summary>The videos a limit leaves to choose from, as the download does: up to it, or the smallest above when there are none.</summary>
    public List<MediaFormat> VideoUpTo(int? maxHeight)
    {
        var all = Formats.Where(f => f.HasVideo && f.Lines is not null).ToList();
        var within = all.Where(f => maxHeight is null || f.Lines <= maxHeight).ToList();
        return within.Count > 0 ? within : all.Where(f => f.Lines == all.Min(x => x.Lines)).ToList();
    }

    /// <summary>Best size estimate for best video+audio within maxHeight.</summary>
    public (long? Bytes, bool Estimate) EstimateSize(int? maxHeight, bool audioOnly, Func<MediaFormat, bool>? videoFilter = null)
    {
        // streamed formats (HLS) often list no size: then bitrate × length, marked as an estimate
        (long?, bool) Of(MediaFormat? f) => f is null ? (null, false)
            : f.Size is not null ? (f.Size, f.SizeIsEstimate)
            : f.Tbr is > 0 && Duration is > 0 ? ((long)(f.Tbr.Value * 125 * Duration.Value), true) : (null, false);
        var audio = Formats.Where(f => f.HasAudio && !f.HasVideo).OrderByDescending(f => f.Tbr ?? 0).FirstOrDefault();
        if (audioOnly) return Of(audio ?? Formats.Where(f => f.HasAudio).OrderByDescending(f => f.Tbr ?? 0).FirstOrDefault());
        var video = (maxHeight is null ? Formats.Where(f => f.HasVideo) : VideoUpTo(maxHeight)).Where(f => !f.Watermarked && (videoFilter is null || videoFilter(f)))
            .OrderByDescending(f => f.Lines ?? 0).ThenByDescending(f => f.Size is not null).ThenByDescending(f => f.Tbr ?? 0).FirstOrDefault();
        if (video is null) return (null, false);
        if (video.HasAudio || audio is null) return Of(video);
        var (v, ve) = Of(video);
        var (au, ae) = Of(audio);
        return v is { } vb && au is { } ab ? (vb + ab, ve || ae) : (null, false);
    }

    public static MediaInfo Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var r = doc.RootElement;
        var info = Read(r);
        if (info.Extractor != "Instagram") return info;
        if (info.IsPlaylist && r.TryGetProperty("entries", out var es) && es.ValueKind == JsonValueKind.Array)
        {
            var items = es.EnumerateArray().Select((e, i) => (e, n: i + 1)).Where(x => x.e.ValueKind == JsonValueKind.Object)
                .Select(x => Named(Read(x.e)) with { Item = Int(x.e, "playlist_index") ?? x.n, Json = x.e.GetRawText() })
                .Where(i => i.Formats.Count > 0 || i.Thumbnail is not null).ToList();
            if (items.Count > 0) return items.Count == 1 ? items[0] : Named(info) with { IsPlaylist = false, Items = items, Thumbnail = items[0].Thumbnail };
        }
        return info.IsPhoto ? Named(info) : info;

        // yt-dlp calls every post "Video by …": a photo or a set goes by the first line its author wrote
        MediaInfo Named(MediaInfo i) =>
            (Str(r, "description") ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() is { } line ? i with { Title = line }
            : i.Uploader is { } by ? i with { Title = $"{by} {Str(r, "id")}" } : i;
    }

    /// <summary>
    /// Whether an Instagram picture is the cover of a video, by the kind its image server writes into the link ("efg", base64:
    /// "….regular_photo.…", "….video_default_cover_frame.…"). A video whose streams are missing must not be offered as a photo.
    /// </summary>
    private static bool IsCover(string url)
    {
        var efg = System.Text.RegularExpressions.Regex.Match(url, "[?&]efg=([^&]+)").Groups[1].Value;
        if (efg.Length == 0) return false;
        try
        {
            var b = Uri.UnescapeDataString(efg).Replace('-', '+').Replace('_', '/').TrimEnd('=');
            return System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(b.PadRight((b.Length + 3) / 4 * 4, '='))).Contains(".video_", StringComparison.Ordinal);
        }
        catch (FormatException) { return false; }
    }

    private static MediaInfo Read(JsonElement r)
    {
        var isPlaylist = Str(r, "_type") is "playlist" or "multi_video";
        var formats = new List<MediaFormat>();
        if (r.TryGetProperty("formats", out var fs) && fs.ValueKind == JsonValueKind.Array)
            foreach (var f in fs.EnumerateArray())
            {
                var exact = Long(f, "filesize");
                var approx = Long(f, "filesize_approx");
                formats.Add(new MediaFormat(Str(f, "format_id") ?? "", Str(f, "ext") ?? "", Int(f, "width"), Int(f, "height"), Dbl(f, "fps"),
                    Str(f, "vcodec"), Str(f, "acodec"), exact ?? approx, exact is null && approx is not null, Dbl(f, "tbr"),
                    Str(f, "format_note") ?? Str(f, "format"), Str(f, "dynamic_range"), Str(f, "language")));
            }
        var entries = new List<PlaylistEntry>();
        if (r.TryGetProperty("entries", out var es) && es.ValueKind == JsonValueKind.Array)
        {
            var i = 0;
            foreach (var e in es.EnumerateArray())
            {
                i++;
                if (e.ValueKind != JsonValueKind.Object) continue;
                var url = Str(e, "url") ?? Str(e, "webpage_url");
                if (url is null) continue;
                entries.Add(new PlaylistEntry(Int(e, "playlist_index") ?? i, Str(e, "id") ?? url, Str(e, "title"), url, Dbl(e, "duration"), Str(e, "availability")));
            }
        }
        var thumbnail = Str(r, "thumbnail") ?? BestThumb(r);
        return new MediaInfo(Str(r, "id") ?? "", Str(r, "title") ?? Str(r, "id") ?? "", Str(r, "uploader") ?? Str(r, "channel"),
            thumbnail, Dbl(r, "duration"), Str(r, "webpage_url") ?? Str(r, "original_url") ?? "",
            Str(r, "extractor_key") ?? "", isPlaylist, formats, entries, Keys(r, "subtitles"), Keys(r, "automatic_captions"),
            Str(r, "upload_date"), r.TryGetProperty("is_live", out var live) && live.ValueKind == JsonValueKind.True)
        {
            IsPhoto = !isPlaylist && formats.Count == 0 && Str(r, "extractor_key") == "Instagram" && thumbnail is not null && !IsCover(thumbnail),
        };
    }

    private static string? BestThumb(JsonElement r) =>
        r.TryGetProperty("thumbnails", out var t) && t.ValueKind == JsonValueKind.Array && t.GetArrayLength() > 0 ? Str(t[t.GetArrayLength() - 1], "url") : null;

    private static IReadOnlyList<string> Keys(JsonElement r, string name) =>
        r.TryGetProperty(name, out var s) && s.ValueKind == JsonValueKind.Object ? s.EnumerateObject().Select(p => p.Name).Where(n => n != "live_chat").ToList() : [];

    private static string? Str(JsonElement e, string p) => e.TryGetProperty(p, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    private static double? Dbl(JsonElement e, string p) => e.TryGetProperty(p, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;
    private static long? Long(JsonElement e, string p) => Dbl(e, p) is { } d ? (long)d : null;
    private static int? Int(JsonElement e, string p) => Dbl(e, p) is { } d ? (int)d : null;
}
