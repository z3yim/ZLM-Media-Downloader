using System.Diagnostics;
using ZLM.MediaDownloader.Engines.Processes;

namespace ZLM.MediaDownloader.Tests;

public class ProcessRunnerTests
{
    [Fact]
    public async Task Streams_output_and_returns_exit_code()
    {
        if (!OperatingSystem.IsWindows()) return;
        var lines = new List<string>();
        var code = await ProcessRunner.RunAsync("cmd.exe", ["/c", "echo one& echo two& exit 3"], lines.Add, null, CancellationToken.None);
        Assert.Equal(3, code);
        Assert.Equal(["one", "two"], lines.Select(l => l.Trim()));
    }

    [Fact]
    public async Task Cancel_kills_the_process_tree_quickly()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
        var sw = Stopwatch.StartNew();
        // cmd starts a child ping: both must die on cancel.
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ProcessRunner.RunAsync("cmd.exe", ["/c", "ping -n 30 127.0.0.1 >nul"], null, null, cts.Token));
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(10), $"took {sw.Elapsed}");
    }
}
