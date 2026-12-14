using System.Text.Json;
using ZLM.MediaDownloader.Engines.Processes;

namespace ZLM.MediaDownloader.Engines.FFmpeg;

/// <summary>
/// "Maximum compatibility": MP4 with H.264 (8-bit 4:2:0) video and AAC audio, which every player opens, Windows Media
/// Player Legacy included (it has no AV1, VP9 or Opus decoder). yt-dlp first asks the source for exactly that; this
/// checks the file it wrote and converts only the streams that are not compatible, at the same resolution.
/// </summary>
public static class Compatibility
{
    public sealed record Streams(string? Video, string? PixelFormat, string? Audio)
    {
        public bool VideoOk => Video is null || Video == "h264" && PixelFormat is null or "yuv420p" or "yuvj420p";
        public bool AudioOk => Audio is null or "aac";
    }

    /// <summary>The first real video stream (not an embedded cover picture) and the first audio stream.</summary>
    public static Streams Parse(string ffprobeJson)
    {
        using var doc = JsonDocument.Parse(ffprobeJson);
        string? video = null, pix = null, audio = null;
        if (doc.RootElement.TryGetProperty("streams", out var list))
            foreach (var s in list.EnumerateArray())
            {
                var type = s.TryGetProperty("codec_type", out var t) ? t.GetString() : null;
                var name = s.TryGetProperty("codec_name", out var n) ? n.GetString() : null;
                var cover = s.TryGetProperty("disposition", out var d) && d.TryGetProperty("attached_pic", out var ap) && ap.GetInt32() == 1;
                if (type == "video" && !cover && video is null) { video = name; pix = s.TryGetProperty("pix_fmt", out var p) ? p.GetString() : null; }
                else if (type == "audio" && audio is null) audio = name;
            }
        return new Streams(video, pix, audio);
    }

    /// <summary>ffmpeg arguments: copy what already fits, convert the rest (H.264 at high quality, AAC 192 kb/s).</summary>
    public static List<string> FixArguments(string input, string output, Streams s) =>
    [
        "-hide_banner", "-nostdin", "-y", "-loglevel", "error", "-i", input,
        "-map", "0:V:0?", "-map", "0:a:0?", "-map_metadata", "0",
        .. s.VideoOk ? ["-c:v", "copy"] : new[] { "-c:v", "libx264", "-preset", "medium", "-crf", "18", "-pix_fmt", "yuv420p" },
        .. s.AudioOk ? ["-c:a", "copy"] : new[] { "-c:a", "aac", "-b:a", "192k" },
        "-movflags", "+faststart", output,
    ];

    /// <summary>Checks <paramref name="file"/> and converts it in place when needed. Returns the path of the compatible file.</summary>
    public static async Task<string> EnsureAsync(string ffmpeg, string ffprobe, string file, string workFolder, Action? converting, Action<string>? log, CancellationToken ct)
    {
        var (code, json, err) = await ProcessRunner.CaptureAsync(ffprobe,
            ["-v", "error", "-show_entries", "stream=codec_type,codec_name,pix_fmt:stream_disposition=attached_pic", "-of", "json", "--", file], ct).ConfigureAwait(false);
        if (code != 0) throw new InvalidOperationException("ffprobe could not read the file: " + err.Trim());
        var s = Parse(json);
        log?.Invoke($"[ZLM] Compatibility check: video {s.Video ?? "none"} {s.PixelFormat}, audio {s.Audio ?? "none"}");
        if (s.VideoOk && s.AudioOk && file.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase)) return file;

        converting?.Invoke();
        Directory.CreateDirectory(workFolder);
        var tmp = Path.Combine(workFolder, Guid.NewGuid().ToString("N") + ".mp4"); // in the app's temp folder: cleaned if anything goes wrong
        try
        {
            var args = FixArguments(file, tmp, s);
            log?.Invoke("> ffmpeg " + string.Join(' ', args));
            var errors = new List<string>();
            var rc = await ProcessRunner.RunAsync(ffmpeg, args, null, l => { errors.Add(l); log?.Invoke(l); }, ct).ConfigureAwait(false);
            if (rc != 0) throw new InvalidOperationException(errors.LastOrDefault(l => l.Length > 0) ?? $"ffmpeg exited with {rc}");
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
