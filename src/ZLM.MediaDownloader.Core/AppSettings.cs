using System.Text.Json;
using System.Text.Json.Serialization;
using ZLM.MediaDownloader.Engines;
using ZLM.MediaDownloader.Engines.YtDlp;

namespace ZLM.MediaDownloader.Core;

/// <summary>All user settings. Holds no passwords or cookies, so export is always safe.</summary>
public sealed record AppSettings
{
    public string Language { get; init; } = "auto";         // auto ar en
    public string Theme { get; init; } = "system";          // system light dark
    /// <summary>Settings layout version; 2 = the single-screen app, 3 = its one design, 4 = copied links are detected from the start of a new installation (<see cref="Upgraded"/>).</summary>
    public int UiVersion { get; init; }
    /// <summary>The window's size and place on the screen ("left,top,right,bottom"); null = the standard size, centred.</summary>
    public string? WindowPlace { get; init; }
    public string DownloadFolder { get; init; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "ZLM");
    public int MaxConcurrent { get; init; } = 3;
    public bool Sequential { get; init; }
    public int AutoRetries { get; init; } = 3;
    public DownloadKind DefaultKind { get; init; } = DownloadKind.VideoAudio;
    /// <summary>null = the highest the source offers (4K, 8K, 60 fps, HDR included).</summary>
    public int? DefaultMaxHeight { get; init; }
    /// <summary>false = highest original quality (default); true = MP4 + H.264 + AAC that every player opens.</summary>
    public bool VideoCompatible { get; init; }
    public string DefaultContainer { get; init; } = "mp4";
    public string DefaultAudioFormat { get; init; } = "mp3";
    public string DefaultAudioQuality { get; init; } = "0";
    /// <summary>Audio files are saved without tags and pictures (MP3zero). On for a new installation; a file from before the switch existed keeps it off (<see cref="SettingsStore"/>).</summary>
    public bool CleanAudio { get; init; } = true;
    public bool EmbedMetadata { get; init; } = true;
    public bool EmbedThumbnail { get; init; } = true;
    public bool WriteSubtitles { get; init; }
    public bool AutoSubtitles { get; init; }
    public string SubtitleLanguages { get; init; } = "ar,en";
    public string SubtitleFormat { get; init; } = "srt";
    public bool EmbedSubtitles { get; init; } = true;
    public string FileNameTemplate { get; init; } = YtDlpArguments.DefaultTemplate;
    public bool FolderPerPlaylist { get; init; } = true;
    public bool SkipDownloaded { get; init; } = true;
    public string? RateLimit { get; init; }
    public int Retries { get; init; } = 10;
    public int FragmentConcurrency { get; init; } = 4;
    public string? Proxy { get; init; }
    public int? ForceIpVersion { get; init; }
    public bool Notifications { get; init; } = true;
    public bool PreventSleep { get; init; }
    /// <summary>Minimizing hides the window to the notification area (off by default).</summary>
    public bool MinimizeToTray { get; init; }
    /// <summary>Links to the four sites copied while the app runs are read at once (on by default; nothing copied is kept).</summary>
    public bool ClipboardMonitor { get; init; } = true;
    /// <summary>Updated from a version where that was off by default: the question whether to turn it on is still to be answered.</summary>
    public bool AskDetect { get; init; }
    public bool NotifyFound { get; init; } = true;
    public bool NotifyDone { get; init; } = true;
    public bool NotifyFailed { get; init; } = true;
    public bool UseGpu { get; init; } = true;
    /// <summary>"Check engines for updates automatically" (on by default; a file without the key keeps it on).</summary>
    public bool AutoUpdateEngines { get; init; } = true;
    public string YtDlpChannel { get; init; } = "stable";
    public bool CheckAppUpdates { get; init; } = true;
    public bool ClearCacheOnStart { get; init; }
    /// <summary>Until 1.1.8 one time for all engines; now only where <see cref="EngineChecks"/> has nothing yet.</summary>
    public DateTimeOffset? LastEngineCheck { get; init; }
    /// <summary>Each engine's own schedule, by its name (<c>EngineManager.Name</c>).</summary>
    public IReadOnlyDictionary<string, EngineCheck> EngineChecks { get; init; } = new Dictionary<string, EngineCheck>();
    public bool FirstRunDone { get; init; }
    /// <summary>"Pro mode": shows the Advanced settings tab and the yt-dlp console.</summary>
    public bool ShowAdvanced { get; init; }
    /// <summary>Downloads page shows one line per download.</summary>
    public bool CompactList { get; init; }
    public AdvancedOptions Advanced { get; init; } = new();
    /// <summary>Accent colour name from <c>Accents</c> in the app; "teal" is the ZLM default.</summary>
    public string Accent { get; init; } = "teal";
    /// <summary>Program run before each download, given the link as its only argument (never through a shell).</summary>
    public string? BeforeProgram { get; init; }
    /// <summary>Program run after each completed download, given the file path as its only argument.</summary>
    public string? AfterProgram { get; init; }
    public IReadOnlyList<Preset> Presets { get; init; } = [];
    public IReadOnlyList<Subscription> Subscriptions { get; init; } = [];
    /// <summary>Install exactly this yt-dlp release tag instead of the newest one (blank = newest).</summary>
    public string? YtDlpPinnedTag { get; init; }
    /// <summary>terms_version of legal/legal.json the user accepted at first run (null = not yet). Names per ZLM-LEGAL-1 §5.</summary>
    [JsonPropertyName("legal_accepted_version")] public string? LegalAcceptedVersion { get; init; }
    [JsonPropertyName("legal_accepted_at")] public DateTimeOffset? LegalAcceptedAt { get; init; }

    public DownloadRequest NewRequest(string url) => new()
    {
        Url = url, OutputDirectory = DownloadFolder, Kind = DefaultKind, MaxHeight = DefaultMaxHeight, Container = DefaultContainer,
        AudioFormat = DefaultAudioFormat, AudioQuality = DefaultAudioQuality, CleanAudio = CleanAudio, EmbedMetadata = EmbedMetadata, EmbedThumbnail = EmbedThumbnail,
        WriteSubtitles = WriteSubtitles, AutoSubtitles = AutoSubtitles, SubtitleLanguages = SubtitleLanguages, SubtitleFormat = SubtitleFormat,
        EmbedSubtitles = EmbedSubtitles, OutputTemplate = FileNameTemplate, RateLimit = RateLimit, Retries = Retries,
        FragmentConcurrency = FragmentConcurrency, Proxy = Proxy, ForceIpVersion = ForceIpVersion,
        Advanced = ShowAdvanced ? Advanced : new AdvancedOptions(),
    };

    /// <summary>
    /// The settings in today's layout; a new installation passes here too. Before version 2 (the single-screen app): highest
    /// quality, and options of the old pages that no longer have a place are off. Before version 4 "Detect copied links" was
    /// off from the start and written like that to every file, so nobody can tell that "off" from the user's own: it stays
    /// off, and the user is asked once (<see cref="AskDetect"/>). Everything else stays as it was.
    /// </summary>
    public AppSettings Upgraded()
    {
        if (UiVersion >= 4) return this;
        var s = this with { UiVersion = 4, AskDetect = !ClipboardMonitor };
        return UiVersion >= 2 ? s : s with
        {
            DefaultMaxHeight = null, DefaultKind = DownloadKind.VideoAudio,
            DefaultContainer = DefaultContainer is "mp4" or "mkv" ? DefaultContainer : "mp4",
            DefaultAudioFormat = DefaultAudioFormat is "mp3" or "m4a" or "flac" or "wav" ? DefaultAudioFormat : "mp3",
            ShowAdvanced = false, BeforeProgram = null, AfterProgram = null, MinimizeToTray = false,
        };
    }

    public EngineCheck CheckOf(string engine) => EngineChecks.GetValueOrDefault(engine) ?? new EngineCheck { Checked = LastEngineCheck };

    /// <summary>The app may look for this engine's update by itself now. Off = nothing goes online by itself; only "Update and repair" does.</summary>
    public bool EngineIsDue(string engine, DateTimeOffset now) => AutoUpdateEngines && CheckOf(engine).IsDue(now);

    public AppSettings WithEngineCheck(string engine, bool reached, DateTimeOffset now) =>
        this with { EngineChecks = new Dictionary<string, EngineCheck>(EngineChecks) { [engine] = CheckOf(engine).After(reached, now) } };

    /// <summary>The preset whose link pattern matches this URL's host, if any (first match wins).</summary>
    public Preset? PresetFor(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u)
            ? Presets.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.UrlPattern) &&
                p.UrlPattern.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Any(h => u.Host.Equals(h, StringComparison.OrdinalIgnoreCase) || u.Host.EndsWith("." + h, StringComparison.OrdinalIgnoreCase)))
            : null;
}

/// <summary>When one engine was last looked up at its source, and how often in a row that has failed since.</summary>
public sealed record EngineCheck
{
    public DateTimeOffset? Checked { get; init; }
    public DateTimeOffset? Failed { get; init; }
    public int Failures { get; init; }

    /// <summary>A day after the last check; after a failure 1, 2, 4, 8, 16 and then 24 hours. A time in the future (the PC's clock was set back) does not count.</summary>
    public bool IsDue(DateTimeOffset now)
    {
        bool Since(DateTimeOffset? then, double hours) => then is not { } t || t > now || now - t >= TimeSpan.FromHours(hours);
        return Failures > 0 ? Since(Failed, Math.Min(24, Math.Pow(2, Failures - 1))) : Since(Checked, 24);
    }

    public EngineCheck After(bool reached, DateTimeOffset now) => reached ? new() { Checked = now } : this with { Failed = now, Failures = Failures + 1 };
}

/// <summary>A named set of download choices. UrlPattern: comma-separated hosts (e.g. "tiktok.com, vm.tiktok.com") to pick it automatically.</summary>
public sealed record Preset
{
    public required string Name { get; init; }
    public string? UrlPattern { get; init; }
    public DownloadKind Kind { get; init; } = DownloadKind.VideoAudio;
    public int? MaxHeight { get; init; }
    public string Container { get; init; } = "mp4";
    public string AudioFormat { get; init; } = "mp3";
    public string AudioQuality { get; init; } = "0";
    public bool WriteSubtitles { get; init; }
    public string? Folder { get; init; }

    public DownloadRequest Apply(DownloadRequest r) => r with
    {
        Kind = Kind, MaxHeight = MaxHeight, Container = Container, AudioFormat = AudioFormat, AudioQuality = AudioQuality,
        WriteSubtitles = WriteSubtitles || r.WriteSubtitles, OutputDirectory = string.IsNullOrWhiteSpace(Folder) ? r.OutputDirectory : Folder,
    };
}

/// <summary>A channel or playlist checked on a schedule; new items (not yet downloaded) are queued.</summary>
public sealed record Subscription
{
    public required string Url { get; init; }
    public string? Name { get; init; }
    public int EveryHours { get; init; } = 24;
    /// <summary>Only look at the newest N entries each time.</summary>
    public int Latest { get; init; } = 10;
    public DownloadKind Kind { get; init; } = DownloadKind.VideoAudio;
    public int? MaxHeight { get; init; }
    public bool Enabled { get; init; } = true;
    public DateTimeOffset? LastChecked { get; init; }
    /// <summary>Item ids already listed when subscribed or last checked; only items not in here count as new.</summary>
    public IReadOnlyList<string> Known { get; init; } = [];

    public bool IsDue(DateTimeOffset now) => Enabled && (LastChecked is null || now - LastChecked >= TimeSpan.FromHours(Math.Max(1, EveryHours)));
}

public sealed class SettingsStore(AppPaths paths)
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    public AppSettings Current { get; private set; } = new();
    public event Action<AppSettings>? Changed;

    /// <summary>The file could not be written (full disk, no access). The change still applies until the app closes.</summary>
    public event Action<Exception>? SaveFailed;

    public AppSettings Load()
    {
        Current = Read(paths.Settings);
        if (File.Exists(paths.Settings) && File.Exists(paths.Settings + ".bak") && ReadOne(paths.Settings) is null)
            try { File.Copy(paths.Settings + ".bak", paths.Settings, overwrite: true); } // a good file again, before the next save makes a copy of it
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return Current;
    }

    /// <summary>
    /// Reads a settings file without creating or changing anything. One damaged by a power loss or a failing disk gives the
    /// copy kept from the save before (<see cref="Save"/>); without any readable file, the defaults. Never blocks the start.
    /// </summary>
    public static AppSettings Read(string file) => ReadOne(file) ?? ReadOne(file + ".bak") ?? new();

    private static AppSettings? ReadOne(string file)
    {
        for (var i = 0; i < 5 && File.Exists(file); i++)
            try { return Parse(File.ReadAllText(file)); }
            catch (JsonException) { return null; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Thread.Sleep(100); } // held for a moment (a backup, an antivirus)
        return null;
    }

    private static AppSettings? Parse(string json)
    {
        var s = JsonSerializer.Deserialize<AppSettings>(json, Json);
        return s is null || json.Contains($"\"{nameof(AppSettings.CleanAudio)}\"", StringComparison.Ordinal) ? s : s with { CleanAudio = false }; // written before the switch existed: audio files go on as they were
    }

    public void Save(AppSettings s)
    {
        Current = Validate(s);
        var tmp = paths.Settings + ".tmp";
        try
        {
            using (var f = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough)) // on the disk before it takes the old one's place
                f.Write(JsonSerializer.SerializeToUtf8Bytes(Current, Json));
            if (File.Exists(paths.Settings)) File.Replace(tmp, paths.Settings, paths.Settings + ".bak", ignoreMetadataErrors: true);
            else File.Move(tmp, paths.Settings);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { SaveFailed?.Invoke(e); }
        Changed?.Invoke(Current);
    }

    public void Export(string file) => File.WriteAllText(file, JsonSerializer.Serialize(Current with { WindowPlace = null, LastEngineCheck = null, EngineChecks = new Dictionary<string, EngineCheck>(), FirstRunDone = true, Advanced = Current.Advanced with { Headers = null }, Proxy = Current.Proxy is null ? null : YtDlpArguments.RedactProxy(Current.Proxy) }, Json));

    public void Import(string file)
    {
        var s = Parse(File.ReadAllText(file)) ?? throw new InvalidDataException("Not a settings file.");
        Save(s with { WindowPlace = Current.WindowPlace, LastEngineCheck = Current.LastEngineCheck, EngineChecks = Current.EngineChecks, FirstRunDone = true, LegalAcceptedVersion = Current.LegalAcceptedVersion, LegalAcceptedAt = Current.LegalAcceptedAt });
    }

    // the terms acceptance is this user's answer, not a setting: reset and import keep it
    public void Reset() => Save(new AppSettings { WindowPlace = Current.WindowPlace, LastEngineCheck = Current.LastEngineCheck, EngineChecks = Current.EngineChecks, FirstRunDone = true, LegalAcceptedVersion = Current.LegalAcceptedVersion, LegalAcceptedAt = Current.LegalAcceptedAt });

    private static AppSettings Validate(AppSettings s) => s with
    {
        MaxConcurrent = Math.Clamp(s.MaxConcurrent, 1, 10),
        AutoRetries = Math.Clamp(s.AutoRetries, 0, 10),
        Retries = Math.Clamp(s.Retries, 0, 50),
        FragmentConcurrency = Math.Clamp(s.FragmentConcurrency, 1, 16),
        DownloadFolder = string.IsNullOrWhiteSpace(s.DownloadFolder) ? new AppSettings().DownloadFolder : s.DownloadFolder,
        EngineChecks = s.EngineChecks ?? new Dictionary<string, EngineCheck>(),
        FileNameTemplate = string.IsNullOrWhiteSpace(s.FileNameTemplate) ? YtDlpArguments.DefaultTemplate : s.FileNameTemplate,
    };
}
