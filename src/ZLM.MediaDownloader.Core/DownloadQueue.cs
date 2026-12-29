using System.Collections.ObjectModel;
using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.Core;

public delegate Task<DownloadOutcome> DownloadRunner(DownloadRequest request, IProgress<DownloadProgress> progress, Action<StageInfo> stage,
    Action<string> log, CancellationToken ct);

/// <summary>
/// The download queue: concurrency limit, stop &amp; resume, cancel, automatic retry of network errors, and recovery after a crash.
/// UI-free: collection changes are posted through <paramref name="post"/> (the UI thread in the app, inline in tests or a bot).
/// </summary>
public sealed class DownloadQueue(DownloadRunner runner, IJobStore store, Func<AppSettings> settings, Action<Action>? post = null)
{
    private readonly Action<Action> _post = post ?? (a => a());
    private readonly Dictionary<DownloadJob, Running> _running = [];
    private readonly object _gate = new();
    private sealed record Running(CancellationTokenSource Cts) { public JobStatus? StopAs { get; set; } }

    public ObservableCollection<DownloadJob> Jobs { get; } = [];
    public event Action<DownloadJob>? JobFinished;
    public event Action? ActiveCountChanged;
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(3);

    public int ActiveCount { get { lock (_gate) return _running.Count; } }

    /// <summary>Something is downloading, converting, or about to (also between two automatic tries). Read it where the queue is posted: the UI thread.</summary>
    public bool HasWork { get { lock (_gate) return _running.Count > 0 || Jobs.Any(j => j.Status == JobStatus.Queued); } }

    /// <summary>Load unfinished jobs from the last session. Anything that was running is now "interrupted" and can be resumed.</summary>
    public void Restore()
    {
        foreach (var j in store.LoadUnfinished())
        {
            if (j.Status is JobStatus.Downloading or JobStatus.Processing) { j.Status = JobStatus.Interrupted; store.Save(j); }
            // headers are never stored with a job; take them from the current settings again
            if (settings() is { ShowAdvanced: true } s) j.Request = j.Request with { Advanced = j.Request.Advanced with { Headers = s.Advanced.Headers } };
            _post(() => Jobs.Add(j));
        }
    }

    public DownloadJob Enqueue(DownloadRequest request, Action<DownloadJob>? describe = null)
    {
        YtDlpArguments.RequireHttpUrl(request.Url);
        var job = new DownloadJob { Request = request };
        describe?.Invoke(job);
        store.Save(job);
        _post(() => { Jobs.Add(job); PumpCore(); });
        return job;
    }

    public void Pause(DownloadJob j) => Stop(j, JobStatus.Paused);
    public void Cancel(DownloadJob j) => Stop(j, JobStatus.Cancelled);

    public void Resume(DownloadJob j)
    {
        if (!j.CanResume) return;
        j.Status = JobStatus.Queued;
        j.Error = ErrorCode.None;
        j.ErrorText = null;
        store.Save(j);
        Pump();
    }

    public void Retry(DownloadJob j) { j.Attempts = 0; Resume(j); }

    public void Remove(DownloadJob j)
    {
        Cancel(j);
        store.Delete(j.Id);
        _post(() => Jobs.Remove(j));
    }

    public void MoveUp(DownloadJob j) => _post(() =>
    {
        var i = Jobs.IndexOf(j);
        if (i > 0) Jobs.Move(i, i - 1);
    });

    public void PauseAll() { foreach (var j in Snapshot()) if (j.IsActive || j.Status == JobStatus.Queued) Pause(j); }
    public void ResumeAll() { foreach (var j in Snapshot()) if (j.Status is JobStatus.Paused or JobStatus.Interrupted) Resume(j); }
    public void CancelAll() { foreach (var j in Snapshot()) if (!j.IsFinished) Cancel(j); }
    public void RetryFailed() { foreach (var j in Snapshot()) if (j.Status == JobStatus.Failed) Retry(j); }

    /// <summary>Removes finished jobs from the list. They stay in History.</summary>
    public void ClearFinished() => _post(() => { foreach (var j in Jobs.Where(j => j.IsFinished).ToList()) Jobs.Remove(j); });

    private List<DownloadJob> Snapshot() { lock (_gate) return [.. Jobs]; }

    private void Stop(DownloadJob j, JobStatus status)
    {
        lock (_gate)
        {
            if (_running.TryGetValue(j, out var r)) { r.StopAs = status; r.Cts.Cancel(); return; }
        }
        if (j.IsFinished && status == JobStatus.Paused) return;
        if (j.Status is JobStatus.Completed) return;
        j.Status = status;
        store.Save(j);
    }

    /// <summary>Starts queued jobs up to the limit. Safe to call from any thread: the work runs where <c>post</c> sends it.</summary>
    public void Pump() => _post(PumpCore);

    private void PumpCore()
    {
        var s = settings();
        var limit = s.Sequential ? 1 : Math.Max(1, s.MaxConcurrent);
        lock (_gate)
        {
            foreach (var j in Jobs.Where(j => j.Status == JobStatus.Queued))
            {
                if (_running.Count >= limit) break;
                if (_running.ContainsKey(j)) continue;
                var r = new Running(new CancellationTokenSource());
                _running[j] = r;
                _ = RunAsync(j, r);
            }
            var pos = 0;
            foreach (var j in Jobs) j.QueuePosition = j.Status == JobStatus.Queued ? ++pos : 0;
        }
        ActiveCountChanged?.Invoke();
    }

    private async Task RunAsync(DownloadJob j, Running r)
    {
        await Task.Yield();
        j.Status = JobStatus.Downloading;
        j.Stage = null;
        j.ItemsDone = 0;
        j.Attempts++;
        store.Save(j);
        var lastUi = DateTime.MinValue;
        var progress = new InlineProgress<DownloadProgress>(p =>
        {
            j.Waiting = false;
            if (j.Status == JobStatus.Processing) { j.Status = JobStatus.Downloading; j.Stage = null; }
            var now = DateTime.UtcNow;
            if ((now - lastUi).TotalMilliseconds < 200 && p.Status == "downloading") return; // keep the UI calm
            lastUi = now;
            j.DownloadedBytes = p.DownloadedBytes ?? j.DownloadedBytes;
            j.TotalBytes = p.TotalBytes ?? j.TotalBytes;
            j.TotalIsEstimate = p.TotalIsEstimate;
            j.Speed = p.SpeedBytesPerSecond;
            j.Eta = p.EtaSeconds;
            j.Percent = p.Percent;
            j.ItemsDone = p.ItemsDone ?? j.ItemsDone;
        });
        try
        {
            var outcome = await runner(j.Request, progress, st =>
            {
                if (st.Status == "started" && st.PostProcessor == "ThumbnailsConvertor") return; // the cover, before anything is downloaded
                if (st.Status == "started") { j.Status = JobStatus.Processing; j.Stage = st.PostProcessor; }
                else if (st.Status == YtDlpClient.InfoStatus)
                {
                    if (string.IsNullOrWhiteSpace(j.Title) && !string.IsNullOrWhiteSpace(st.Title)) j.Title = st.Title;
                    if (string.IsNullOrEmpty(j.ThumbnailUrl) && st.PostProcessor.StartsWith("http", StringComparison.OrdinalIgnoreCase)) j.ThumbnailUrl = st.PostProcessor;
                }
            }, l => { j.AppendLog(l); if (l.Contains(". Retrying", StringComparison.Ordinal)) j.Waiting = true; }, r.Cts.Token).ConfigureAwait(false);

            if (outcome.Success)
            {
                j.OutputPath = outcome.Files.LastOrDefault() ?? j.OutputPath;
                j.NotCleaned = outcome.NotCleaned; // before the status: whoever hears of the end says this too
                j.Percent = 100;
                j.Status = outcome.Skipped ? JobStatus.Skipped : JobStatus.Completed;
                j.CompletedAt = DateTimeOffset.UtcNow;
                j.Error = ErrorCode.None;
            }
            else
            {
                j.FailedAt = Failure.StageOf(j.Request.Kind, j.Stage, j.DownloadedBytes, outcome.Error);
                j.Error = outcome.Error;
                j.ErrorText = outcome.ErrorText;
                if (outcome.Left is { Count: > 0 } left) j.Request = j.Request with { Set = left }; // every later try is only for these
                if (ErrorClassifier.IsTransient(outcome.Error) && j.Attempts <= settings().AutoRetries)
                {
                    j.AppendLog($"[ZLM] Network problem, retrying automatically ({j.Attempts}/{settings().AutoRetries})…");
                    j.Waiting = true;
                    await Task.Delay(RetryDelay * j.Attempts, r.Cts.Token).ConfigureAwait(false);
                    j.Status = JobStatus.Queued;
                }
                else j.Status = JobStatus.Failed;
            }
        }
        catch (OperationCanceledException)
        {
            j.Status = r.StopAs ?? JobStatus.Cancelled;
            if (j.Status == JobStatus.Cancelled) j.Error = ErrorCode.Cancelled;
        }
        catch (Exception e)
        {
            var code = e is AnalyzeException ae ? ae.Code : e is System.ComponentModel.Win32Exception ? ErrorCode.EngineBroken : e is UnauthorizedAccessException ? ErrorCode.SaveDenied : ErrorCode.Unknown;
            j.FailedAt = Failure.StageOf(j.Request.Kind, j.Stage, j.DownloadedBytes, code);
            j.Error = code;
            j.ErrorText = e.Message;
            j.Status = JobStatus.Failed;
            j.AppendLog("[ZLM] " + e.Message);
        }
        finally
        {
            lock (_gate) _running.Remove(j);
            r.Cts.Dispose();
            j.Waiting = false;
            j.Speed = null;
            j.Eta = null;
            j.Stage = null;
        }
        store.Save(j);
        if (j.IsFinished || j.Status == JobStatus.Paused) JobFinished?.Invoke(j);
        Pump();
    }
}

/// <summary>IProgress that calls back on the reporting thread (no SynchronizationContext capture).</summary>
public sealed class InlineProgress<T>(Action<T> onReport) : IProgress<T>
{
    public void Report(T value) => onReport(value);
}
