using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.Tests;

public class YtDlpProgressParserTests
{
    [Fact]
    public void Parses_exact_total()
    {
        Assert.True(YtDlpProgressParser.TryParse("ZLMP|downloading|512|1024|NA|2048.5|7|abc", out var p));
        Assert.Equal(1024, p.TotalBytes);
        Assert.False(p.TotalIsEstimate);
        Assert.Equal(50, p.Percent);
        Assert.Equal(7, p.EtaSeconds);
        Assert.Equal("abc", p.MediaId);
    }

    [Fact]
    public void Marks_estimate_when_only_approximate_total()
    {
        Assert.True(YtDlpProgressParser.TryParse("ZLMP|downloading|100.0|NA|400.7|NA|NA|NA", out var p));
        Assert.Equal(400, p.TotalBytes);
        Assert.True(p.TotalIsEstimate);
        Assert.Null(p.SpeedBytesPerSecond);
        Assert.Null(p.MediaId);
    }

    [Fact]
    public void Unknown_total_gives_null_percent()
    {
        Assert.True(YtDlpProgressParser.TryParse("ZLMP|downloading|100|NA|NA|NA|NA|x", out var p));
        Assert.Null(p.Percent);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("[download]  12.0% of 10MiB")]
    [InlineData("ZLMP|too|few")]
    [InlineData("ZLMP||1|2|3|4|5|6")]
    public void Rejects_other_lines(string? line) => Assert.False(YtDlpProgressParser.TryParse(line, out _));
}
