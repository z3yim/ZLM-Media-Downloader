using System.Diagnostics;
using System.Text;

namespace ZLM.MediaDownloader.Engines.Processes;

/// <summary>Runs an engine executable, streams its output line by line, and kills the whole process tree on cancel.</summary>
public static class ProcessRunner
{
    public static async Task<int> RunAsync(string fileName, IEnumerable<string> arguments, Action<string>? onStdout, Action<string>? onStderr,
        CancellationToken ct, string? workingDirectory = null, JobObject? job = null)
    {
        var psi = new ProcessStartInfo(fileName)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = workingDirectory ?? "",
        };
        foreach (var a in arguments) psi.ArgumentList.Add(a);
        psi.Environment["PYTHONIOENCODING"] = "utf-8";
        psi.Environment["PYTHONUTF8"] = "1";

        using var p = Process.Start(psi) ?? throw new InvalidOperationException($"Could not start {fileName}.");
        (job ?? JobObject.Shared).Attach(p);
        p.StandardInput.Close(); // engines must never wait for keyboard input
        var outTask = Pump(p.StandardOutput, onStdout);
        var errTask = Pump(p.StandardError, onStderr);
        try
        {
            await p.WaitForExitAsync(ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            try { p.Kill(entireProcessTree: true); } catch (InvalidOperationException) { /* already exited */ }
            await p.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
            throw;
        }
        await Task.WhenAll(outTask, errTask).ConfigureAwait(false);
        return p.ExitCode;
    }

    public static async Task<(int Code, string Out, string Err)> CaptureAsync(string fileName, IEnumerable<string> arguments, CancellationToken ct, string? workingDirectory = null)
    {
        var o = new StringBuilder();
        var e = new StringBuilder();
        var code = await RunAsync(fileName, arguments, l => o.AppendLine(l), l => e.AppendLine(l), ct, workingDirectory).ConfigureAwait(false);
        return (code, o.ToString(), e.ToString());
    }

    private static async Task Pump(StreamReader reader, Action<string>? sink)
    {
        while (await reader.ReadLineAsync().ConfigureAwait(false) is { } line) sink?.Invoke(line);
    }
}
