namespace ZLM.MediaDownloader.Engines.YtDlp;

/// <summary>
/// Builds yt-dlp argument lists. Arguments are always a list (ProcessStartInfo.ArgumentList), never a shell string,
/// and the URL goes after "--" so a value starting with "-" can never be read as an option.
/// </summary>
public static class YtDlpArguments
{
    public const string ProgressTemplate =
        "download:" + YtDlpProgressParser.Prefix +
        "%(progress.status)s|%(progress.downloaded_bytes)s|%(progress.total_bytes)s|%(progress.total_bytes_estimate)s|%(progress.speed)s|%(progress.eta)s|%(info.id)s";

    public const string StagePrefix = "ZLMS|";
    public const string FilePrefix = "ZLMF|";
    /// <summary>The target file's path, printed before anything is fetched.</summary>
    public const string NamePrefix = "ZLMN|";
    /// <summary>Which format yt-dlp actually picked (shown in the job log; proves the no-watermark choice for TikTok).</summary>
    public const string FormatPrefix = "ZLMI|";
    public const string DefaultTemplate = "%(title).150B [%(id)s].%(ext)s";

    /// <summary>Options every run gets: our engines, UTF-8, no user config file, machine-readable progress.</summary>
    public static List<string> Common(EngineLocations engines)
    {
        var a = new List<string> { "--ignore-config", "--no-colors", "--encoding", "utf-8", "--newline" };
        if (engines.FfmpegDirectory is { } ff) a.AddRange(["--ffmpeg-location", ff]);
        if (engines.DenoPath is { } deno) a.AddRange(["--js-runtimes", "deno:" + deno]);
        if (engines.CacheDirectory is { } cache) a.AddRange(["--cache-dir", cache]);
        // no player_client here: the engine's own choice is used, and a site's "not a robot" check is never asked around
        return a;
    }

    public static IReadOnlyList<string> ForDownload(DownloadRequest r, EngineLocations engines)
    {
        var uri = RequireHttpUrl(r.Url);
        if (string.IsNullOrWhiteSpace(r.OutputDirectory)) throw new ArgumentException("Output directory is required.", nameof(r));

        var a = Common(engines);
        a.AddRange([
            "--windows-filenames", "--continue", "--no-overwrites",
            "--progress", "--progress-template", ProgressTemplate,
            "--progress-template", "postprocess:" + StagePrefix + "%(progress.status)s|%(progress.postprocessor)s",
            "--print", "video:" + NamePrefix + "%(filename)s",
            "--print", "before_dl:" + FormatPrefix + "%(thumbnail)s|%(title)s", // title last: it may contain |
            "--print", "after_move:" + FilePrefix + "%(filepath)s", "--no-quiet", "--no-simulate",
            "--paths", r.OutputDirectory,
            "--output", string.IsNullOrWhiteSpace(r.OutputTemplate) ? DefaultTemplate : r.OutputTemplate,
            "--retries", r.Retries.ToString(), "--fragment-retries", r.Retries.ToString(),
            // a dropped connection: wait 1, 2, 4 … 30 s between tries (about 3 minutes in all) instead of failing within seconds;
            // the part already downloaded is kept and the download goes on from there
            "--retry-sleep", "http:exp=1:30", "--retry-sleep", "fragment:exp=1:30",
            // yt-dlp applies --limit-rate per fragment thread, so a speed limit only holds with one thread
            "--concurrent-fragments", (string.IsNullOrWhiteSpace(r.RateLimit) ? Math.Clamp(r.FragmentConcurrency, 1, 16) : 1).ToString(),
            r.NoPlaylist ? "--no-playlist" : "--yes-playlist",
        ]);
        if (r.Item is { } item) a.AddRange(["--playlist-items", item.ToString(System.Globalization.CultureInfo.InvariantCulture)]);
        var fromInfo = r.InfoJsonPath is { } info && File.Exists(info);
        if (engines.TempDirectory is { } temp) a.AddRange(["--paths", "temp:" + temp]);

        var wm = r.PreferNoWatermark ? "[format_note!*=?watermark]" : ""; // "?": a format without a note counts as clean
        var lang = string.IsNullOrWhiteSpace(r.AudioLanguage) ? "" : $"[language^={r.AudioLanguage}]";
        switch (r.Kind)
        {
            case DownloadKind.VideoAudio when r.Compatible && r.FormatId is null:
                // the highest resolution and frame rate the source has, whatever its codec: compatible is about the codec, not a smaller
                // picture. H.264 wins only among equals (nothing to convert), then SDR, which 8-bit H.264 can hold; the rest is
                // converted afterwards (YtDlpClient)
                a.AddRange(["--format", $"bv*{wm}+ba{Aac}{lang}/bv*{wm}+ba{lang}/bv*{wm}+ba{Aac}/bv*{wm}+ba/b{wm}/bv*+ba/b"]);
                a.AddRange(["--merge-output-format", "mp4", "--format-sort", $"{Resolution(r.MaxHeight)},fps,+hdr,vcodec:h264", "--remux-video", "mp4"]);
                break;
            case DownloadKind.VideoAudio:
                a.AddRange(["--format", r.FormatId is { } id ? $"{id}+ba{lang}/{id}+ba/{id}" : $"bv*{wm}+ba{lang}/bv*{wm}+ba/b{wm}/bv*+ba/b"]);
                AddContainer(a, r.Container, r.MaxHeight);
                break;
            case DownloadKind.VideoOnly:
                a.AddRange(["--format", r.FormatId ?? $"bv{wm}/bv/bv*"]);
                AddContainer(a, r.Container, r.MaxHeight);
                break;
            case DownloadKind.AudioOnly: // M4A: the source's own AAC is copied, where the usual best (Opus) would be encoded again
                // TikTok's only audio-only format is the song a post uses, whole and without the speech: the sound comes out of the video file
                var own = ("." + uri.Host).EndsWith(".tiktok.com", StringComparison.OrdinalIgnoreCase) ? $"b{wm}/b" : (r.AudioFormat == "m4a" ? $"ba{Aac}{lang}/" : "") + $"ba{lang}/ba/b";
                a.AddRange(["--format", r.FormatId ?? own, "--extract-audio", "--audio-format", r.AudioFormat, "--audio-quality", r.AudioQuality]);
                break;
            case DownloadKind.Subtitles:
                a.AddRange(["--skip-download", "--write-subs", "--sub-langs", r.SubtitleLanguages, "--convert-subs", r.SubtitleFormat]);
                if (r.AutoSubtitles) a.Add("--write-auto-subs");
                break;
            case DownloadKind.Thumbnail:
                a.AddRange(["--skip-download", "--write-thumbnail", "--convert-thumbnails", "jpg"]);
                break;
        }

        if (r.Kind is DownloadKind.VideoAudio or DownloadKind.VideoOnly or DownloadKind.AudioOnly)
        {
            var clean = r.CleanAudio && r.Kind == DownloadKind.AudioOnly; // what would only be removed again is not fetched
            if (r.EmbedMetadata && !clean) a.Add("--embed-metadata");
            if (r.EmbedChapters && r.Kind != DownloadKind.AudioOnly) a.Add("--embed-chapters");
            var thumbOk = r.Kind != DownloadKind.AudioOnly || r.AudioFormat is "mp3" or "m4a" or "flac" or "opus" or "ogg" or "best";
            if (r.EmbedThumbnail && !clean && thumbOk && r.Container != "webm") a.AddRange(["--embed-thumbnail", "--convert-thumbnails", "jpg"]);
            if (r.WriteSubtitles && r.Kind != DownloadKind.AudioOnly)
            {
                a.AddRange(["--write-subs", "--sub-langs", r.SubtitleLanguages, "--convert-subs", r.SubtitleFormat]);
                if (r.AutoSubtitles) a.Add("--write-auto-subs");
                if (r.EmbedSubtitles) a.Add("--embed-subs");
            }
            if (!string.IsNullOrWhiteSpace(r.Section)) a.AddRange(["--download-sections", r.Section]);
            if (!string.IsNullOrWhiteSpace(r.DateAfter)) a.AddRange(["--dateafter", r.DateAfter]);
        }

        AddAdvanced(a, r.Advanced, r.Kind);
        AddNetwork(a, r.RateLimit, r.Proxy, r.ForceIpVersion, r.CookiesFromBrowser, r.VideoPassword);
        // the analysis already read the site: start from its JSON (the link is checked above all the same)
        if (fromInfo) a.AddRange(["--load-info-json", r.InfoJsonPath!]);
        else a.AddRange(["--", uri.AbsoluteUri]);
        return a;
    }

    /// <summary>
    /// Options refused in custom arguments: they run programs, read other config or browser data, update the engine
    /// outside the Engine Manager, or move output where the app cannot track it.
    /// </summary>
    public static readonly IReadOnlySet<string> Blocked = new HashSet<string>(StringComparer.Ordinal)
    {
        "--exec", "--exec-before-download", "--no-exec", "--netrc-cmd", "--config-location", "--config-locations", "--ignore-config",
        "--batch-file", "-a", "--load-info-json", "--cookies-from-browser", "--cookies", "-U", "--update", "--update-to",
        "-P", "--paths", "-o", "--output", "--print-to-file", "--plugin-dirs", "--",
        "--alias", "--downloader", "--external-downloader", "--downloader-args", "--external-downloader-args",
        "--ffmpeg-location", "--js-runtimes", "--use-postprocessor", "--netrc-location", "--postprocessor-args", "--ppa",
    };

    /// <summary>Splits text like a command line (double quotes group, backslash-quote escapes); no shell is involved.</summary>
    public static List<string> SplitArgs(string? text)
    {
        var list = new List<string>();
        if (string.IsNullOrWhiteSpace(text)) return list;
        var cur = new System.Text.StringBuilder();
        bool quoted = false, any = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '\\' && i + 1 < text.Length && text[i + 1] == '"') { cur.Append('"'); i++; any = true; }
            else if (c == '"') { quoted = !quoted; any = true; }
            else if (char.IsWhiteSpace(c) && !quoted) { if (any) { list.Add(cur.ToString()); cur.Clear(); any = false; } }
            else { cur.Append(c); any = true; }
        }
        if (any) list.Add(cur.ToString());
        return list;
    }

    /// <summary>The custom arguments, or the first refused option.</summary>
    public static (List<string> Args, string? Refused) CheckCustom(string? text)
    {
        var args = SplitArgs(text);
        var bad = args.FirstOrDefault(IsRefused);
        return (args, bad);
    }

    // Real options that merely share a prefix with a refused one.
    private static readonly HashSet<string> ExactAllowed = new(StringComparer.Ordinal) { "--print", "--netrc" };

    // Long options by name or unique prefix (yt-dlp accepts "--exe" for "--exec"); short options also when attached or combined ("-o<path>", "-wo").
    private static bool IsRefused(string t)
    {
        if (t.StartsWith("--", StringComparison.Ordinal))
        {
            var name = t.Split('=')[0];
            return name == "--" || Blocked.Contains(name) || (!ExactAllowed.Contains(name) && Blocked.Any(b => b.StartsWith("--", StringComparison.Ordinal) && name.Length > 3 && b.StartsWith(name, StringComparison.Ordinal)));
        }
        return t.Length > 1 && t[0] == '-' && t.Skip(1).Any(c => Blocked.Contains("-" + c));
    }

    private static void AddAdvanced(List<string> a, AdvancedOptions o, DownloadKind kind)
    {
        var media = kind is DownloadKind.VideoAudio or DownloadKind.VideoOnly or DownloadKind.AudioOnly;
        if (media && !string.IsNullOrWhiteSpace(o.SponsorBlockRemove)) a.AddRange(["--sponsorblock-remove", o.SponsorBlockRemove.Trim()]);
        if (media && !string.IsNullOrWhiteSpace(o.SponsorBlockMark)) a.AddRange(["--sponsorblock-mark", o.SponsorBlockMark.Trim()]);
        if (o.SleepRequests is > 0) a.AddRange(["--sleep-requests", o.SleepRequests.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)]);
        if (o.SleepMin is > 0)
        {
            a.AddRange(["--sleep-interval", o.SleepMin.Value.ToString()]);
            if (o.SleepMax > o.SleepMin) a.AddRange(["--max-sleep-interval", o.SleepMax.Value.ToString()]);
        }
        foreach (var line in Lines(o.Headers))
            if (line.IndexOf(':') > 0) a.AddRange(["--add-header", line]);
        if (o.RestrictFilenames) a.Add("--restrict-filenames");
        if (o.TrimFilenames is > 10) a.AddRange(["--trim-filenames", o.TrimFilenames.Value.ToString()]);
        if (o.NoPart) a.Add("--no-part");
        a.Add(o.UseServerMtime ? "--mtime" : "--no-mtime");
        if (o.WriteInfoJson) a.Add("--write-info-json");
        if (o.WriteDescription) a.Add("--write-description");
        if (o.WriteComments) a.Add("--write-comments");
        if (o.FixupPolicy is "never" or "warn" or "force" or "detect_or_warn") a.AddRange(["--fixup", o.FixupPolicy]);
        if (!string.IsNullOrWhiteSpace(o.PostprocessorArgs)) a.AddRange(["--postprocessor-args", o.PostprocessorArgs.Trim()]);
        if (o.SocketTimeout is > 0) a.AddRange(["--socket-timeout", o.SocketTimeout.Value.ToString()]);
        if (o.FileAccessRetries is >= 0) a.AddRange(["--file-access-retries", o.FileAccessRetries.Value.ToString()]);
        if (o.ExtractorRetries is >= 0) a.AddRange(["--extractor-retries", o.ExtractorRetries.Value.ToString()]);
        if (media && o.SplitChapters) a.Add("--split-chapters");
        foreach (var line in Lines(o.ExtractorArgs))
            if (line.IndexOf(':') > 0) a.AddRange(["--extractor-args", line]);
        if (o.Verbose) a.Add("--verbose");
        var (custom, refused) = CheckCustom(o.CustomArgs);
        if (refused is not null) throw new ArgumentException($"This option is not allowed in custom arguments: {refused}");
        a.AddRange(custom);
    }

    private static IEnumerable<string> Lines(string? text) =>
        (text ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public static IReadOnlyList<string> ForAnalyze(string url, EngineLocations engines, string? proxy = null, int? ip = null, string? cookiesFromBrowser = null)
    {
        var a = Common(engines);
        a.AddRange(["--dump-single-json", "--flat-playlist", "--no-warnings", "--socket-timeout", "10"]); // a site that stays silent: 10 s, not yt-dlp's 20
        if (IsInstagram(url)) a.Add("--ignore-no-formats-error"); // photos have none; MediaInfo.Parse tells them from a video that lost its streams
        AddNetwork(a, null, proxy, ip, cookiesFromBrowser, null);
        a.AddRange(["--", RequireHttpUrl(url).AbsoluteUri]);
        return a;
    }

    private static bool IsInstagram(string url) => new Uri(url).Host is var h && (h == "instagram.com" || h.EndsWith(".instagram.com", StringComparison.OrdinalIgnoreCase));

    private const string Aac = "[acodec~='^(mp4a|aac)']";

    /// <summary>yt-dlp's "res" is the shorter side, so a limit of 1080p also means 1080×1920; with no such size, the next one up.</summary>
    private static string Resolution(int? max) => max is { } m ? $"res:{m}" : "res";

    private static void AddContainer(List<string> a, string container, int? max)
    {
        var c = container is "mp4" or "mkv" or "webm" or "mov" ? container : "mp4";
        a.AddRange(["--merge-output-format", c]);
        // highest resolution, then frame rate, then HDR, then the better codec and sound: the container has no say (remuxed below, never re-encoded)
        a.AddRange(["--format-sort", Resolution(max) + ",fps,hdr:12" + (c == "webm" ? ",ext:webm:webm" : "")]);
        if (c != "webm") a.AddRange(["--remux-video", c]); // webm cannot hold H.264/AAC; keep the merged file as is
    }

    private static void AddNetwork(List<string> a, string? rate, string? proxy, int? ip, string? cookiesFromBrowser, string? password)
    {
        if (!string.IsNullOrWhiteSpace(rate)) a.AddRange(["--limit-rate", rate.Trim()]);
        if (!string.IsNullOrWhiteSpace(proxy)) a.AddRange(["--proxy", proxy.Trim()]);
        if (ip == 4) a.Add("--force-ipv4");
        if (ip == 6) a.Add("--force-ipv6");
        if (!string.IsNullOrWhiteSpace(cookiesFromBrowser)) a.AddRange(["--cookies-from-browser", cookiesFromBrowser]);
        if (!string.IsNullOrWhiteSpace(password)) a.AddRange(["--video-password", password]);
    }

    public static Uri RequireHttpUrl(string url)
    {
        if (!Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("Only http(s) links are accepted.", nameof(url));
        return uri;
    }

    /// <summary>Copy of an argument list safe for logs: secrets replaced.</summary>
    public static IEnumerable<string> Redact(IReadOnlyList<string> args)
    {
        for (var i = 0; i < args.Count; i++)
        {
            var t = args[i];
            if (t == "--") { foreach (var rest in args.Skip(i)) yield return rest; yield break; } // the link: never an option
            if (t.StartsWith("--", StringComparison.Ordinal))
            {
                var eq = t.IndexOf('=');
                var name = eq < 0 ? t : t[..eq];
                if (Secret(name) is not { } full) { yield return t; continue; }
                Func<string, string> hide = full == "--proxy" ? RedactProxy : _ => "***";
                if (eq >= 0) yield return name + "=" + hide(t[(eq + 1)..]);
                else
                {
                    yield return t;
                    if (i + 1 < args.Count) yield return hide(args[++i]);
                }
            }
            else if (t.Length > 1 && t[0] == '-' && t.IndexOfAny(SecretShort) is var at and > 0)
            {
                // shortcut: a short value option before the secret letter ("-op") hides more than needed; harmless in a log
                yield return t[..(at + 1)] + (at + 1 < t.Length ? "***" : "");
                if (at + 1 == t.Length && i + 1 < args.Count) { yield return "***"; i++; }
            }
            else yield return t;
        }
    }

    /// <summary>Options whose value is a secret (or a file of them); yt-dlp also takes any unambiguous start of a long name.</summary>
    private static readonly string[] SecretLong = ["--password", "--video-password", "--ap-password", "--client-certificate-password", "--twofactor", "--cookies", "--add-headers", "--proxy"];
    private static readonly char[] SecretShort = ['p', '2']; // -p = --password, -2 = --twofactor

    private static string? Secret(string name) =>
        SecretLong.FirstOrDefault(s => s == name) ?? (name.Length > 3 && !ExactAllowed.Contains(name) ? SecretLong.FirstOrDefault(s => s.StartsWith(name, StringComparison.Ordinal)) : null);

    /// <summary>The user name and password of a proxy, with or without a scheme ("user:pass@host:8080" means http to yt-dlp).</summary>
    public static string RedactProxy(string proxy)
    {
        var start = proxy.IndexOf("://", StringComparison.Ordinal) is var s and >= 0 ? s + 3 : 0;
        var at = proxy.LastIndexOf('@');
        return at > start ? proxy[..start] + "***" + proxy[at..] : proxy;
    }
}

/// <summary>Where the helper engines are; any can be null (yt-dlp then falls back to PATH / its own defaults).</summary>
/// <param name="TempDirectory">Where unfinished parts and pre-merge files go, so only finished files reach the download folder.</param>
public sealed record EngineLocations(string YtDlpPath, string? FfmpegDirectory, string? DenoPath, string? CacheDirectory, string? TempDirectory = null);
