namespace ZLM.MediaDownloader.Core;

public sealed record HistoryQuery(string? Search = null, string? Platform = null, DateTimeOffset? Since = null, string? Kind = null, bool OnlyFinished = true);

/// <summary>Persistence for jobs. The SQLite implementation lives in Data; tests use an in-memory one.</summary>
public interface IJobStore
{
    void Save(DownloadJob job);
    IReadOnlyList<DownloadJob> LoadUnfinished();
    IReadOnlyList<DownloadJob> Query(HistoryQuery q);
    bool HasCompleted(string mediaId);
    void Delete(long id);
    void ClearFinished();
}
