namespace ZLM.MediaDownloader.Core;

/// <summary>Jobs live only while the app runs: no download history is written anywhere (user decision, 2026-12-14).</summary>
public sealed class MemoryJobStore : IJobStore
{
    private readonly Dictionary<long, DownloadJob> _jobs = [];
    private long _next;

    public void Save(DownloadJob job)
    {
        lock (_jobs)
        {
            if (job.Id == 0) job.Id = ++_next;
            _jobs[job.Id] = job;
        }
    }

    public IReadOnlyList<DownloadJob> LoadUnfinished() => [];

    public IReadOnlyList<DownloadJob> Query(HistoryQuery q) { lock (_jobs) return [.. _jobs.Values]; }

    public bool HasCompleted(string mediaId) { lock (_jobs) return _jobs.Values.Any(j => j.MediaId == mediaId && j.Status == JobStatus.Completed); }

    public void Delete(long id) { lock (_jobs) _jobs.Remove(id); }

    public void ClearFinished() { lock (_jobs) foreach (var j in _jobs.Values.Where(j => j.IsFinished).ToList()) _jobs.Remove(j.Id); }
}
