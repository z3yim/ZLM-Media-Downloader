using System.Text.Json;
using ZLM.MediaDownloader.Engines.Processes;

namespace ZLM.MediaDownloader.Engines.FFmpeg;

/// <summary>
/// "Maximum compatibility": MP4 with H.264 (8-bit 4:2:0) video and AAC audio, which every player opens, Windows Media
/// Player Legacy included (it has no AV1, VP9 or Opus decoder). yt-dlp first asks the source for exactly that; this
/// checks the file it wrote and converts only the streams that are not compatible, at the same resolution and frame rate.
/// </summary>
public static class Compatibility
{
    public const string DiskFull = "No space left on device";

    public sealed record Streams(string? Video, string? PixelFormat, string? Audio, bool Hdr = false)
    {
        public bool VideoOk => Video is null || Video == "h264" && PixelFormat is null or "yuv420p" or "yuvj420p";
        public bool AudioOk => Audio is null or "aac";
    }

    /// <summary>The first real video stream (not an embedded cover picture) and the first audio stream.</summary>
    public static Streams Parse(string ffprobeJson)
    {
        using var doc = JsonDocument.Parse(ffprobeJson);
        string? video = null, pix = null, audio = null, light = null;
        if (doc.RootElement.TryGetProperty("streams", out var list))
            foreach (var s in list.EnumerateArray())
            {
                var type = s.TryGetProperty("codec_type", out var t) ? t.GetString() : null;
                var name = s.TryGetProperty("codec_name", out var n) ? n.GetString() : null;
                var cover = s.TryGetProperty("disposition", out var d) && d.TryGetProperty("attached_pic", out var ap) && ap.GetInt32() == 1;
                if (type == "video" && !cover && video is null) 
                {
                    video = name;
                    pix = s.TryGetProperty("pix_fmt", out var p) ? p.GetString() : null;
                    light = s.TryGetProperty("color_transfer", out var c) ? c.GetString() : null;
                }
                else if (type == "audio" && audio is null) audio = name;
            }
        return new Streams(video, pix, audio, light is "smpte2084" or "arib-std-b67"); // HDR10 or HLG
    }

    // HDR to the light and colours of a normal screen (H.264 for every player is 8-bit SDR); without this it looks grey and washed out
    private const string ToneMapGpu = "libplacebo=colorspace=bt709:color_primaries=bt709:color_trc=bt709:range=tv:format=yuv420p",
        ToneMapCpu = "setparams=color_primaries=bt2020:colorspace=bt2020nc,zscale=t=linear:npl=100,format=gbrpf32le,zscale=p=bt709,tonemap=hable:desat=0,zscale=t=bt709:m=bt709:r=tv,format=yuv420p";

    /// <summary>
    /// ffmpeg arguments: copy what already fits, convert the rest. Quality counts here, not the size of the file.
    /// <paramref name="gpu"/>: the graphics card does the work (NVENC, Vulkan); it fails at once on a PC that cannot.
    /// </summary>
    public static List<string> FixArguments(string input, string output, Streams s, bool gpu) =>
    [
        "-hide_banner", "-nostdin", "-y", "-loglevel", "error", "-i", input,
        "-map", "0:V:0?", "-map", "0:a:0?", "-map_metadata", "0",
        .. s.VideoOk ? new[] { "-c:v", "copy" } : [
            .. s.Hdr ? ["-vf", gpu ? ToneMapGpu : ToneMapCpu] : new string[0],
            .. gpu ? NvencBest : ["-c:v", "libx264", "-preset", "medium", "-crf", "12"],
            "-pix_fmt", "yuv420p",
        ],
        .. s.AudioOk ? ["-c:a", "copy"] : new[] { "-c:a", "aac", "-b:a", "320k" },
        "-movflags", "+faststart", output,
    ];

    // measured on two real 4K60 scenes against the source (2026-12-28): VMAF 99.9 to 100, worst frame 99.3; x264 CRF 12: 99.5 to 100, worst 98.6.
    // No -maxrate: it would mark even a 720p file as H.264 level 5.1, which older players refuse
    private static readonly string[] NvencBest = ["-c:v", "h264_nvenc", "-preset", "p7", "-tune", "hq", "-rc", "vbr", "-cq", "16", "-b:v", "0",
        "-multipass", "fullres", "-spatial-aq", "1", "-temporal-aq", "1", "-rc-lookahead", "32", "-bf", "3", "-b_ref_mode", "middle"];

    /// <summary>Checks <paramref name="file"/> and converts it in place when needed. Returns the path of the compatible file.</summary>
    public static async Task<string> EnsureAsync(string ffmpeg, string ffprobe, string file, string workFolder, Action? converting, Action<string>? log, CancellationToken ct)
    {
        var (code, json, err) = await ProcessRunner.CaptureAsync(ffprobe,
            ["-v", "error", "-show_entries", "stream=codec_type,codec_name,pix_fmt,color_transfer:stream_disposition=attached_pic", "-of", "json", "--", file], ct).ConfigureAwait(false);
        if (code != 0) throw new InvalidOperationException("ffprobe could not read the file: " + err.Trim());
        var s = Parse(json);
        log?.Invoke($"[ZLM] Compatibility check: video {s.Video ?? "none"} {s.PixelFormat}{(s.Hdr ? " HDR" : "")}, audio {s.Audio ?? "none"}");
        if (s.VideoOk && s.AudioOk && file.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase)) return file;

        converting?.Invoke();
        Directory.CreateDirectory(workFolder);
        var tmp = Path.Combine(workFolder, Guid.NewGuid().ToString("N") + ".mp4"); // in the app's temp folder: cleaned if anything goes wrong
        try
        {
            var errors = new List<string>();
            async Task<int> Convert(bool gpu)
            {
                errors.Clear();
                var args = FixArguments(file, tmp, s, gpu);
                log?.Invoke("> ffmpeg " + string.Join(' ', args));
                return await ProcessRunner.RunAsync(ffmpeg, args, null, l => { errors.Add(l); log?.Invoke(l); }, ct).ConfigureAwait(false);
            }
            var rc = s.VideoOk ? 1 : await Convert(gpu: true).ConfigureAwait(false);
            if (rc != 0 && !errors.Exists(l => l.Contains(DiskFull))) rc = await Convert(gpu: false).ConfigureAwait(false); // no such card, or a picture too large for it
            if (rc != 0) throw new InvalidOperationException(errors.Find(l => l.Contains(DiskFull)) ?? errors.LastOrDefault(l => l.Length > 0) ?? $"ffmpeg exited with {rc}");
            var target = Path.ChangeExtension(file, ".mp4");
            File.Move(tmp, target, overwrite: true);
            if (!string.Equals(target, file, StringComparison.OrdinalIgnoreCase)) File.Delete(file);
            return target;
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }
}
