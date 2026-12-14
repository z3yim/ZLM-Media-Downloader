using System.Globalization;

namespace ZLM.MediaDownloader.Engines.YtDlp;

/// <summary>Parses the machine-readable progress lines produced by <see cref="YtDlpArguments.ProgressTemplate"/>.</summary>
public static class YtDlpProgressParser
{
    public const string Prefix = "ZLMP|";

    public static bool TryParse(string? line, out DownloadProgress progress)
    {
        progress = null!;
        if (line is null || !line.StartsWith(Prefix, StringComparison.Ordinal)) return false;

        // status|downloaded|total|total_estimate|speed|eta|id
        var f = line[Prefix.Length..].Split('|');
        if (f.Length != 7 || f[0].Length == 0) return false;

        var exact = ParseLong(f[2]);
        var estimate = ParseLong(f[3]);
        progress = new DownloadProgress(
            Status: f[0],
            DownloadedBytes: ParseLong(f[1]),
            TotalBytes: exact ?? estimate,
            TotalIsEstimate: exact is null && estimate is not null,
            SpeedBytesPerSecond: ParseDouble(f[4]),
            EtaSeconds: ParseDouble(f[5]) is { } eta ? (int)Math.Round(eta) : null,
            MediaId: f[6] is "NA" or "" ? null : f[6]);
        return true;
    }

    // yt-dlp prints "NA" for missing fields and may print floats for byte counts.
    private static long? ParseLong(string s) => ParseDouble(s) is { } d ? (long)d : null;

    private static double? ParseDouble(string s) =>
        double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && d >= 0 ? d : null;
}
