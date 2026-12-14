-- ZLM Media Downloader local database (SQLite, WAL). Version 1. Times: ISO-8601 UTC. Sizes: bytes.
CREATE TABLE IF NOT EXISTS schema_version (version INTEGER NOT NULL);

-- Queue and history in one table: a finished row is a history entry.
CREATE TABLE IF NOT EXISTS downloads (
  id               INTEGER PRIMARY KEY,
  url              TEXT NOT NULL,
  platform         TEXT NOT NULL,
  media_id         TEXT,
  title            TEXT,
  uploader         TEXT,
  thumbnail_url    TEXT,
  duration_s       REAL,
  kind             TEXT NOT NULL,
  format_label     TEXT,
  options_json     TEXT NOT NULL,          -- exact request, for resume and "download again"; never contains passwords
  output_dir       TEXT NOT NULL,
  output_path      TEXT,                   -- set only after the file is verified on disk
  status           TEXT NOT NULL CHECK (status IN ('queued','downloading','processing','paused','interrupted','completed','skipped','failed','cancelled')),
  total_bytes      INTEGER,
  total_is_estimate INTEGER NOT NULL DEFAULT 0,
  downloaded_bytes INTEGER NOT NULL DEFAULT 0,
  attempts         INTEGER NOT NULL DEFAULT 0,
  error_code       TEXT,
  error_message    TEXT,
  playlist_title   TEXT,
  playlist_index   INTEGER,
  created_at       TEXT NOT NULL,
  completed_at     TEXT
);
CREATE INDEX IF NOT EXISTS ix_downloads_status    ON downloads (status);
CREATE INDEX IF NOT EXISTS ix_downloads_completed ON downloads (completed_at);
CREATE INDEX IF NOT EXISTS ix_downloads_media     ON downloads (media_id);
