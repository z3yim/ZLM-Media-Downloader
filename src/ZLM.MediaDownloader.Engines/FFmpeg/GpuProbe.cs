using ZLM.MediaDownloader.Engines.Processes;

namespace ZLM.MediaDownloader.Engines.FFmpeg;

public sealed record GpuEncoders(IReadOnlyList<string> Working)
{
    public string Vendor => Working.FirstOrDefault() switch
    {
        { } e when e.Contains("nvenc", StringComparison.Ordinal) => "NVIDIA NVENC",
        { } e when e.Contains("amf", StringComparison.Ordinal) => "AMD AMF",
        { } e when e.Contains("qsv", StringComparison.Ordinal) => "Intel Quick Sync",
        _ => "",
    };

    /// <summary>GPU encoder for codec (h264 / hevc / av1), or null when only the CPU can do it.</summary>
    public string? For(string codec) => Working.FirstOrDefault(e => e.StartsWith(codec + "_", StringComparison.Ordinal));
}

/// <summary>Finds hardware encoders that really work on this PC: listed by ffmpeg AND pass a tiny test encode.</summary>
public static class GpuProbe
{
    private static readonly string[] Candidates =
        ["h264_nvenc", "hevc_nvenc", "av1_nvenc", "h264_amf", "hevc_amf", "av1_amf", "h264_qsv", "hevc_qsv", "av1_qsv"];

    public static async Task<GpuEncoders> DetectAsync(string ffmpeg, CancellationToken ct)
    {
        var (_, list, _) = await ProcessRunner.CaptureAsync(ffmpeg, ["-hide_banner", "-encoders"], ct).ConfigureAwait(false);
        var working = new List<string>();
        foreach (var enc in Candidates.Where(c => list.Contains(" " + c + " ", StringComparison.Ordinal)))
        {
            var (code, _, _) = await ProcessRunner.CaptureAsync(ffmpeg,
                ["-hide_banner", "-loglevel", "error", "-f", "lavfi", "-i", "color=c=black:s=256x256:d=0.2", "-frames:v", "3", "-c:v", enc, "-f", "null", "-"], ct).ConfigureAwait(false);
            if (code == 0) working.Add(enc);
        }
        return new GpuEncoders(working);
    }
}
