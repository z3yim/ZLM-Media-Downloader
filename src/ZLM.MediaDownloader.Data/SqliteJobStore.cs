using System.Globalization;
using Microsoft.Data.Sqlite;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.Data;

/// <summary>SQLite queue + history. One short-lived connection per call (pooled), WAL so the UI can read while a job writes.</summary>
public sealed class SqliteJobStore : IJobStore
{
    private readonly string _cs;
    private readonly object _gate = new();

    public SqliteJobStore(string file)
    {
        _cs = new SqliteConnectionStringBuilder { DataSource = file, Pooling = true }.ToString();
        using var c = Open();
        Exec(c, "PRAGMA journal_mode=WAL;");
        using var s = typeof(SqliteJobStore).Assembly.GetManifestResourceStream("ZLM.MediaDownloader.Data.Schema.sql")!;
        Exec(c, new StreamReader(s).ReadToEnd());
        if (Scalar(c, "SELECT COUNT(*) FROM schema_version") == 0) Exec(c, "INSERT INTO schema_version VALUES (1)");
    }

    private SqliteConnection Open()
    {
        var c = new SqliteConnection(_cs);
        c.Open();
        return c;
    }

    public void Save(DownloadJob j)
    {
        lock (_gate)
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = j.Id == 0
                ? """
                  INSERT INTO downloads (url, platform, media_id, title, uploader, thumbnail_url, duration_s, kind, format_label, options_json, output_dir,
                    output_path, status, total_bytes, total_is_estimate, downloaded_bytes, attempts, error_code, error_message, playlist_title, playlist_index,
                    created_at, completed_at)
                  VALUES ($url,$platform,$media,$title,$uploader,$thumb,$dur,$kind,$fmt,$opts,$dir,$path,$status,$total,$est,$done,$att,$err,$errmsg,$pl,$pli,$created,$completed);
                  SELECT last_insert_rowid();
                  """
                : """
                  UPDATE downloads SET url=$url, platform=$platform, media_id=$media, title=$title, uploader=$uploader, thumbnail_url=$thumb, duration_s=$dur,
                    kind=$kind, format_label=$fmt, options_json=$opts, output_dir=$dir, output_path=$path, status=$status, total_bytes=$total,
                    total_is_estimate=$est, downloaded_bytes=$done, attempts=$att, error_code=$err, error_message=$errmsg, playlist_title=$pl,
                    playlist_index=$pli, completed_at=$completed WHERE id=$id;
                  SELECT $id;
                  """;
            P(cmd, "$id", j.Id); P(cmd, "$url", j.Url); P(cmd, "$platform", j.Platform.Id); P(cmd, "$media", j.MediaId); P(cmd, "$title", j.Title);
            P(cmd, "$uploader", j.Uploader); P(cmd, "$thumb", j.ThumbnailUrl); P(cmd, "$dur", j.Duration); P(cmd, "$kind", j.Request.Kind.ToString());
            P(cmd, "$fmt", j.FormatLabel); P(cmd, "$opts", System.Text.Json.JsonSerializer.Serialize(j.Request with { VideoPassword = null, Advanced = j.Request.Advanced with { Headers = null } }));
            P(cmd, "$dir", j.Request.OutputDirectory); P(cmd, "$path", j.OutputPath); P(cmd, "$status", j.Status.ToString().ToLowerInvariant());
            P(cmd, "$total", j.TotalBytes); P(cmd, "$est", j.TotalIsEstimate ? 1 : 0); P(cmd, "$done", j.DownloadedBytes); P(cmd, "$att", j.Attempts);
            P(cmd, "$err", j.Error == ErrorCode.None ? null : j.Error.ToString()); P(cmd, "$errmsg", j.ErrorText); P(cmd, "$pl", j.PlaylistTitle);
            P(cmd, "$pli", j.PlaylistIndex); P(cmd, "$created", j.CreatedAt.ToString("O")); P(cmd, "$completed", j.CompletedAt?.ToString("O"));
            j.Id = Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
    }

    public IReadOnlyList<DownloadJob> LoadUnfinished() =>
        Read("SELECT * FROM downloads WHERE status NOT IN ('completed','skipped','failed','cancelled') ORDER BY id", _ => { });

    public IReadOnlyList<DownloadJob> Query(HistoryQuery q)
    {
        var sql = "SELECT * FROM downloads WHERE 1=1";
        if (q.OnlyFinished) sql += " AND status IN ('completed','skipped','failed','cancelled')";
        if (!string.IsNullOrWhiteSpace(q.Search)) sql += " AND (title LIKE $s ESCAPE '\\' OR uploader LIKE $s ESCAPE '\\' OR url LIKE $s ESCAPE '\\')";
        if (!string.IsNullOrWhiteSpace(q.Platform)) sql += " AND platform = $p";
        if (q.Since is not null) sql += " AND created_at >= $since";
        if (!string.IsNullOrWhiteSpace(q.Kind)) sql += " AND kind = $k";
        sql += " ORDER BY COALESCE(completed_at, created_at) DESC LIMIT 2000";
        return Read(sql, cmd =>
        {
            P(cmd, "$s", "%" + (q.Search ?? "").Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%");
            P(cmd, "$p", q.Platform); P(cmd, "$since", q.Since?.ToString("O")); P(cmd, "$k", q.Kind);
        });
    }

    public bool HasCompleted(string mediaId)
    {
        lock (_gate)
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM downloads WHERE media_id=$m AND status='completed'";
            P(cmd, "$m", mediaId);
            return Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) > 0;
        }
    }

    public void Delete(long id) => Run("DELETE FROM downloads WHERE id=$id", cmd => P(cmd, "$id", id));
    public void ClearFinished() => Run("DELETE FROM downloads WHERE status IN ('completed','skipped','failed','cancelled')", _ => { });

    private void Run(string sql, Action<SqliteCommand> bind)
    {
        lock (_gate)
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = sql;
            bind(cmd);
            cmd.ExecuteNonQuery();
        }
    }

    private List<DownloadJob> Read(string sql, Action<SqliteCommand> bind)
    {
        lock (_gate)
        {
            using var c = Open();
            using var cmd = c.CreateCommand();
            cmd.CommandText = sql;
            bind(cmd);
            using var r = cmd.ExecuteReader();
            var list = new List<DownloadJob>();
            while (r.Read())
            {
                DownloadRequest req;
                try { req = DownloadJob.RequestFromJson(S(r, "options_json")!); }
                catch (System.Text.Json.JsonException) { continue; } // skip a damaged row rather than fail the whole list
                list.Add(new DownloadJob
                {
                    Id = r.GetInt64(r.GetOrdinal("id")), Request = req, CreatedAt = DateTimeOffset.Parse(S(r, "created_at")!, CultureInfo.InvariantCulture),
                    Title = S(r, "title"), Uploader = S(r, "uploader"), ThumbnailUrl = S(r, "thumbnail_url"), Duration = D(r, "duration_s"),
                    MediaId = S(r, "media_id"), FormatLabel = S(r, "format_label"), OutputPath = S(r, "output_path"),
                    Status = Enum.Parse<JobStatus>(S(r, "status")!, true), TotalBytes = L(r, "total_bytes"), TotalIsEstimate = L(r, "total_is_estimate") == 1,
                    DownloadedBytes = L(r, "downloaded_bytes") ?? 0, Attempts = (int)(L(r, "attempts") ?? 0),
                    Error = Enum.TryParse<ErrorCode>(S(r, "error_code"), out var e) ? e : ErrorCode.None, ErrorText = S(r, "error_message"),
                    PlaylistTitle = S(r, "playlist_title"), PlaylistIndex = (int?)L(r, "playlist_index"),
                    CompletedAt = S(r, "completed_at") is { } ca ? DateTimeOffset.Parse(ca, CultureInfo.InvariantCulture) : null,
                });
            }
            return list;
        }
    }

    private static string? S(SqliteDataReader r, string col) { var i = r.GetOrdinal(col); return r.IsDBNull(i) ? null : r.GetString(i); }
    private static long? L(SqliteDataReader r, string col) { var i = r.GetOrdinal(col); return r.IsDBNull(i) ? null : r.GetInt64(i); }
    private static double? D(SqliteDataReader r, string col) { var i = r.GetOrdinal(col); return r.IsDBNull(i) ? null : r.GetDouble(i); }
    private static void P(SqliteCommand cmd, string name, object? value) { if (cmd.CommandText.Contains(name, StringComparison.Ordinal)) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value); }
    private static void Exec(SqliteConnection c, string sql) { using var cmd = c.CreateCommand(); cmd.CommandText = sql; cmd.ExecuteNonQuery(); }
    private static long Scalar(SqliteConnection c, string sql) { using var cmd = c.CreateCommand(); cmd.CommandText = sql; return Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture); }
}
