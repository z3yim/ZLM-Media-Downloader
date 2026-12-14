using System.Globalization;
using ZLM.MediaDownloader.Engines.Processes;

namespace ZLM.MediaDownloader.Engines.FFmpeg;

public enum ToolKind
{
    ConvertVideo, ConvertAudio, TrimVideo, TrimAudio, ExtractAudio, Merge, Compress, Resize, ChangeFps, ExtractFrames, EditMetadata, EmbedSubtitles,
}

public sealed record Clip(TimeSpan Start, TimeSpan End);

/// <summary>One Media Tools job. Unused fields are ignored by the tool.</summary>
public sealed record ToolRequest
{
    public required ToolKind Kind { get; init; }
    public required string Input { get; init; }
    public required string Output { get; init; }          // file, or folder for ExtractFrames
    public string? SecondInput { get; init; }              // audio for Merge, subtitle for EmbedSubtitles, cover image for EditMetadata
    public string VideoCodec { get; init; } = "h264";      // h264 hevc av1 copy
    public string? AudioCodec { get; init; }               // null = default for container
    public string AudioBitrate { get; init; } = "192k";
    public bool UseGpu { get; init; } = true;
    public IReadOnlyList<Clip> Clips { get; init; } = [];
    public bool Reencode { get; init; }                    // trims: false = stream copy (fast, cuts on keyframes)
    public double? TargetSizeMb { get; init; }
    public int? Height { get; init; }
    public double? Fps { get; init; }
    public double FrameInterval { get; init; } = 1;        // seconds between frames, 0 = every frame
    public string FrameFormat { get; init; } = "png";
    public IReadOnlyDictionary<string, string> Metadata { get; init; } = new Dictionary<string, string>();
    public bool BurnSubtitles { get; init; }
}

public sealed class MediaTools(string ffmpeg, string ffprobe)
{
    public GpuEncoders Gpu { get; set; } = new([]);

    public async Task<double?> ProbeDurationAsync(string file, CancellationToken ct)
    {
        var (code, o, _) = await ProcessRunner.CaptureAsync(ffprobe,
            ["-v", "error", "-show_entries", "format=duration", "-of", "default=noprint_wrappers=1:nokey=1", "--", file], ct).ConfigureAwait(false);
        return code == 0 && double.TryParse(o.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;
    }

    /// <summary>Runs the tool. Returns the files written. Progress is 0..1 per output file.</summary>
    public async Task<IReadOnlyList<string>> RunAsync(ToolRequest r, IProgress<double>? progress, Action<string>? log, CancellationToken ct)
    {
        if (!File.Exists(r.Input)) throw new FileNotFoundException("Input file not found.", r.Input);
        if (Path.GetFullPath(r.Input).Equals(Path.GetFullPath(r.Output), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Output must be a different file from the input.");
        var duration = await ProbeDurationAsync(r.Input, ct).ConfigureAwait(false);
        var outputs = new List<string>();
        string? workDir = null;
        try
        {
            var jobs = new List<(IReadOnlyList<string> Args, string Out, double? Length)>();
            if (r.Kind is ToolKind.TrimVideo or ToolKind.TrimAudio)
            {
                if (r.Clips.Count == 0) throw new ArgumentException("Add at least one clip.");
                for (var i = 0; i < r.Clips.Count; i++)
                {
                    var c = r.Clips[i];
                    if (c.End <= c.Start) throw new ArgumentException($"Clip {i + 1}: end must be after start.");
                    var o = r.Clips.Count == 1 ? r.Output : NumberedPath(r.Output, i + 1);
                    jobs.Add((BuildTrim(r, c, o), o, (c.End - c.Start).TotalSeconds));
                }
            }
            else
            {
                if (r.Kind == ToolKind.EmbedSubtitles && r.BurnSubtitles)
                {
                    // the subtitles filter has its own escaping rules; a plain name in a private work folder avoids them entirely
                    workDir = Directory.CreateTempSubdirectory("zlm-sub-").FullName;
                    File.Copy(r.SecondInput ?? throw new ArgumentException("Choose a subtitle file."), Path.Combine(workDir, "sub" + Path.GetExtension(r.SecondInput)));
                }
                jobs.Add((Build(r, duration), r.Output, duration));
            }

            foreach (var (args, output, length) in jobs)
            {
                if (r.Kind == ToolKind.ExtractFrames) Directory.CreateDirectory(output);
                else Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
                log?.Invoke("> ffmpeg " + string.Join(' ', args));
                var err = new List<string>();
                var code = await ProcessRunner.RunAsync(ffmpeg, args, line => ReportProgress(line, length, progress), l => { err.Add(l); log?.Invoke(l); }, ct, workDir).ConfigureAwait(false);
                if (code != 0) throw new InvalidOperationException(err.LastOrDefault(l => l.Length > 0) ?? $"ffmpeg exited with {code}");
                outputs.Add(output);
            }
            progress?.Report(1);
            return outputs;
        }
        finally
        {
            if (workDir is not null) try { Directory.Delete(workDir, true); } catch (IOException) { }
        }
    }

    private static void ReportProgress(string line, double? length, IProgress<double>? progress)
    {
        if (progress is null || length is not > 0 || !line.StartsWith("out_time_us=", StringComparison.Ordinal)) return;
        if (long.TryParse(line.AsSpan(12), out var us)) progress.Report(Math.Clamp(us / 1e6 / length.Value, 0, 1));
    }

    private static List<string> Start(string input) => ["-hide_banner", "-nostdin", "-y", "-progress", "pipe:1", "-nostats", "-loglevel", "error", "-i", input];

    public IReadOnlyList<string> Build(ToolRequest r, double? duration)
    {
        var a = Start(r.Input);
        switch (r.Kind)
        {
            case ToolKind.ConvertVideo:
                a.AddRange(VideoEncode(r));
                a.AddRange(AudioEncode(r, Ext(r.Output)));
                break;
            case ToolKind.ConvertAudio:
            case ToolKind.ExtractAudio:
                a.Add("-vn");
                a.AddRange(r.Kind == ToolKind.ExtractAudio && r.AudioCodec == "copy" ? ["-c:a", "copy"] : AudioEncode(r, Ext(r.Output)));
                break;
            case ToolKind.Merge:
                a.AddRange(["-i", r.SecondInput ?? throw new ArgumentException("Choose the audio file."), "-map", "0:v:0", "-map", "1:a:0", "-c:v", "copy"]);
                a.AddRange(Ext(r.Output) is "mp4" or "mov" ? ["-c:a", "aac", "-b:a", r.AudioBitrate] : ["-c:a", "copy"]);
                a.Add("-shortest");
                break;
            case ToolKind.Compress:
                if (r.TargetSizeMb is not > 0 || duration is not > 0) throw new ArgumentException("Set a target size; the input duration must be known.");
                var totalKbps = r.TargetSizeMb.Value * 8 * 1024 / duration.Value * 0.95; // 5% for the container
                var audioKbps = Math.Clamp(totalKbps * 0.15, 32, 128);
                var videoKbps = Math.Max(50, totalKbps - audioKbps);
                a.AddRange(VideoEncode(r with { VideoCodec = r.VideoCodec == "copy" ? "h264" : r.VideoCodec }, constantQuality: false));
                a.AddRange(["-b:v", $"{videoKbps:0}k", "-maxrate", $"{videoKbps:0}k", "-bufsize", $"{videoKbps * 2:0}k", "-c:a", "aac", "-b:a", $"{audioKbps:0}k"]);
                break;
            case ToolKind.Resize:
                a.AddRange(["-vf", $"scale=-2:{r.Height ?? throw new ArgumentException("Choose a resolution.")}"]);
                a.AddRange(VideoEncode(r with { VideoCodec = r.VideoCodec == "copy" ? "h264" : r.VideoCodec }));
                a.AddRange(["-c:a", "copy"]);
                break;
            case ToolKind.ChangeFps:
                a.AddRange(["-vf", "fps=" + (r.Fps ?? throw new ArgumentException("Choose a frame rate.")).ToString(CultureInfo.InvariantCulture)]);
                a.AddRange(VideoEncode(r with { VideoCodec = r.VideoCodec == "copy" ? "h264" : r.VideoCodec }));
                a.AddRange(["-c:a", "copy"]);
                break;
            case ToolKind.ExtractFrames:
                if (r.FrameInterval > 0) a.AddRange(["-vf", "fps=1/" + r.FrameInterval.ToString(CultureInfo.InvariantCulture)]);
                a.AddRange(["-fps_mode", "vfr", Path.Combine(r.Output, "frame_%05d." + (r.FrameFormat == "jpg" ? "jpg" : "png"))]);
                return a;
            case ToolKind.EditMetadata:
                var cover = r.SecondInput;
                // "-0:d?" drops data tracks (timecode, chapter text) that m4a/mp3 muxers refuse when copying
                if (cover is not null) a.AddRange(["-i", cover, "-map", "0", "-map", "-0:d?", "-map", "1", "-disposition:v:" + (HasVideo(r.Output) ? "1" : "0"), "attached_pic"]);
                else a.AddRange(["-map", "0", "-map", "-0:d?"]);
                a.AddRange(["-c", "copy"]);
                if (Ext(r.Output) == "mp3") a.AddRange(["-id3v2_version", "3"]);
                foreach (var (k, v) in r.Metadata) a.AddRange(["-metadata", $"{k}={v}"]);
                break;
            case ToolKind.EmbedSubtitles:
                var sub = r.SecondInput ?? throw new ArgumentException("Choose a subtitle file.");
                if (r.BurnSubtitles)
                {
                    a.AddRange(["-vf", "subtitles=sub" + Path.GetExtension(sub)]);
                    a.AddRange(VideoEncode(r with { VideoCodec = r.VideoCodec == "copy" ? "h264" : r.VideoCodec }));
                    a.AddRange(["-c:a", "copy"]);
                }
                else
                {
                    a.AddRange(["-i", sub, "-map", "0", "-map", "1", "-c", "copy", "-c:s", Ext(r.Output) is "mp4" or "mov" ? "mov_text" : Ext(r.Output) == "webm" ? "webvtt" : "copy"]);
                }
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(r));
        }
        a.Add(r.Output);
        return a;
    }

    private List<string> BuildTrim(ToolRequest r, Clip c, string output)
    {
        var a = new List<string> { "-hide_banner", "-nostdin", "-y", "-progress", "pipe:1", "-nostats", "-loglevel", "error",
            "-ss", Ts(c.Start), "-to", Ts(c.End), "-i", r.Input };
        if (r.Reencode)
        {
            if (r.Kind == ToolKind.TrimVideo) a.AddRange(VideoEncode(r with { VideoCodec = r.VideoCodec == "copy" ? "h264" : r.VideoCodec }));
            else a.Add("-vn");
            a.AddRange(AudioEncode(r, Ext(output)));
        }
        else
        {
            if (r.Kind == ToolKind.TrimAudio) a.Add("-vn");
            a.AddRange(["-c", "copy", "-avoid_negative_ts", "make_zero"]);
        }
        a.Add(output);
        return a;
    }

    /// <param name="constantQuality">false when the caller sets a bitrate (Compress).</param>
    private List<string> VideoEncode(ToolRequest r, bool constantQuality = true)
    {
        if (r.VideoCodec == "copy") return ["-c:v", "copy"];
        var gpu = r.UseGpu ? Gpu.For(r.VideoCodec) : null;
        if (gpu is not null)
        {
            // Without these the hardware encoders fall back to a fixed ~2 Mbps, which can make a resize bigger than its source.
            List<string> g = ["-c:v", gpu, "-pix_fmt", "yuv420p"];
            if (constantQuality)
                g.AddRange(gpu.EndsWith("_nvenc") ? ["-rc", "vbr", "-cq", "26", "-b:v", "0"]
                    : gpu.EndsWith("_qsv") ? ["-global_quality", "26"]
                    : ["-rc", "cqp", "-qp_i", "26", "-qp_p", "26"]); // amf
            return g;
        }
        List<string> c = r.VideoCodec switch
        {
            "hevc" => ["-c:v", "libx265", "-preset", "medium", "-tag:v", "hvc1"],
            "av1" => ["-c:v", "libsvtav1", "-preset", "8"],
            "vp9" => ["-c:v", "libvpx-vp9"],
            _ => ["-c:v", "libx264", "-preset", "medium", "-pix_fmt", "yuv420p"],
        };
        if (constantQuality)
            c.AddRange(r.VideoCodec switch { "hevc" => ["-crf", "26"], "av1" => ["-crf", "35"], "vp9" => ["-crf", "32", "-b:v", "0"], _ => ["-crf", "21"] });
        return c;
    }

    private static List<string> AudioEncode(ToolRequest r, string ext)
    {
        if (r.AudioCodec == "copy") return ["-c:a", "copy"];
        return ext switch
        {
            "mp3" => ["-c:a", "libmp3lame", "-b:a", r.AudioBitrate],
            "wav" => ["-c:a", "pcm_s16le"],
            "flac" => ["-c:a", "flac"],
            "opus" => ["-c:a", "libopus", "-b:a", r.AudioBitrate],
            "ogg" => ["-c:a", "libvorbis", "-b:a", r.AudioBitrate],
            "webm" => ["-c:a", "libopus", "-b:a", r.AudioBitrate],
            _ => ["-c:a", "aac", "-b:a", r.AudioBitrate], // m4a aac mp4 mov mkv
        };
    }

    private static string Ext(string path) => Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
    private static bool HasVideo(string path) => Ext(path) is "mp4" or "mkv" or "mov" or "webm";
    private static string Ts(TimeSpan t) => t.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture);

    public static string NumberedPath(string path, int n) =>
        Path.Combine(Path.GetDirectoryName(path) ?? "", $"{Path.GetFileNameWithoutExtension(path)}_{n:00}{Path.GetExtension(path)}");
}
