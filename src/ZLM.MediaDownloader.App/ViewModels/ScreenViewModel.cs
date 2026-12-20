using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines.YtDlp;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App.ViewModels;

public enum ScreenState { Empty, Analyzing, Ready, Working, Done }

public sealed record JobFacts(bool IsProcessing, double Percent, string PercentText, string StageText, string? BytesText, string? SpeedText, string? EtaText);

public sealed record MediaFacts(string Title, string? Uploader, string? ThumbnailUrl, string PlatformId, string? DurationText, string? ResolutionBadge,
    string? ResolutionText, string? FpsText, bool IsHdr, string? SizeText, string VideoHint, string? VideoTag, string? CompatNote, string AudioHint, string? AudioTag, string? Note, bool HasVideo, bool HasAudio, double Shape);

/// <summary>
/// The one screen: paste → automatic analysis → two download buttons → progress → open.
/// The view only binds to this; it holds no logic. Nothing is kept after the app closes.
/// </summary>
public sealed partial class ScreenViewModel : FailureHost
{
    private readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private int _typed; // length of the link box text at the last change
    private bool _taking;
    private DownloadJob? _failed; // the screen's last download, when it failed
    private CancellationTokenSource? _cts;
    private string? _analyzed;      // the link the shown media belongs to
    private MediaInfo? _info;

    public ScreenViewModel()
    {
        _debounce.Tick += (_, _) => { _debounce.Stop(); _ = AnalyzeAsync(); };
        Services.Queue.ActiveCountChanged += () => Application.Current.Dispatcher.BeginInvoke(UpdateOthers);
        Loc.Changed += () => { DescribeMedia(); DescribeJob(); UpdateOthers(); Reword(); };
        Services.Settings.Changed += _ => Application.Current.Dispatcher.BeginInvoke(DescribeMedia); // quality choice changes the button's line
    }

    [ObservableProperty] public partial string Url { get; set; } = "";
    [ObservableProperty] public partial ScreenState State { get; set; }
    /// <summary>A short line that is not a failure: the clipboard is empty, the download was cancelled.</summary>
    [ObservableProperty] public partial string? Notice { get; set; }

    // the media
    [ObservableProperty] public partial string? Title { get; set; }
    [ObservableProperty] public partial string? Uploader { get; set; }
    [ObservableProperty] public partial string? ThumbnailUrl { get; set; }
    [ObservableProperty] public partial string? PlatformId { get; set; }
    [ObservableProperty] public partial double Shape { get; set; } = 16 / 9.0; // the video's width ÷ height
    [ObservableProperty] public partial string? DurationText { get; set; }
    [ObservableProperty] public partial string? ResolutionBadge { get; set; }  // 4K, Full HD, 720p
    [ObservableProperty] public partial string? ResolutionText { get; set; }   // 2160p
    [ObservableProperty] public partial string? FpsText { get; set; }
    [ObservableProperty] public partial bool IsHdr { get; set; }
    [ObservableProperty] public partial string? SizeText { get; set; }
    [ObservableProperty] public partial string? VideoHint { get; set; }
    [ObservableProperty] public partial string? AudioHint { get; set; }
    [ObservableProperty] public partial string? VideoTag { get; set; }         // 1440p, on the video key
    [ObservableProperty] public partial string? AudioTag { get; set; }         // MP3, on the audio key
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(DownloadVideoCommand))] public partial bool HasVideo { get; set; } = true;
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(DownloadAudioCommand))] public partial bool HasAudio { get; set; } = true;
    [ObservableProperty] public partial string? Note { get; set; }             // TikTok watermark note, or what the post does not have
    [ObservableProperty] public partial string? CompatNote { get; set; }       // what "maximum compatibility" will give

    // the current download
    [ObservableProperty] public partial DownloadJob? Job { get; set; }
    [ObservableProperty] public partial double Percent { get; set; }
    [ObservableProperty] public partial string? PercentText { get; set; }
    [ObservableProperty] public partial string? StageText { get; set; }
    [ObservableProperty] public partial string? BytesText { get; set; }
    [ObservableProperty] public partial string? SpeedText { get; set; }
    [ObservableProperty] public partial string? EtaText { get; set; }
    [ObservableProperty] public partial bool IsProcessing { get; set; }
    [ObservableProperty] public partial string? SavedName { get; set; }
    [ObservableProperty] public partial string? SavedWhere { get; set; }
    [ObservableProperty] public partial string? OthersText { get; set; }

    /// <summary>Nothing asked for yet: the four sites are shown.</summary>
    public bool IsStart => State == ScreenState.Empty && !HasUrl;
    public bool IsAnalyzing => State == ScreenState.Analyzing;
    public bool HasMedia => State is ScreenState.Ready or ScreenState.Working or ScreenState.Done;
    public bool IsReady => State == ScreenState.Ready;
    public bool IsWorking => State == ScreenState.Working;
    public bool IsDone => State == ScreenState.Done;
    public bool HasUrl => Url.Length > 0;

    partial void OnStateChanged(ScreenState value)
    {
        foreach (var p in new[] { nameof(IsStart), nameof(IsAnalyzing), nameof(HasMedia), nameof(IsReady), nameof(IsWorking), nameof(IsDone) }) OnPropertyChanged(p);
        ClearLinkCommand.NotifyCanExecuteChanged();
    }

    partial void OnUrlChanged(string value)
    {
        OnPropertyChanged(nameof(HasUrl));
        OnPropertyChanged(nameof(IsStart));
        _debounce.Stop();
        var pasted = value.Length - _typed > 1; // a paste lands as one change; typing comes a character at a time
        _typed = value.Length;
        if (_taking) return; // TakeLink reads it itself
        var links = UrlText.Extract(value);
        if (links.Count == 0)
        {
            if (string.IsNullOrWhiteSpace(value)) { Failure = null; Notice = null; if (State is ScreenState.Analyzing) { _cts?.Cancel(); State = ScreenState.Empty; } }
            else { Notice = null; Failure = new Failure(FailStage.Link, ErrorCode.InvalidUrl); }
            return;
        }
        if (links[0] == _analyzed && State is ScreenState.Ready or ScreenState.Working) return; // same link: keep what is shown (after a download: offer both again)
        if (pasted) { _ = AnalyzeAsync(); return; }
        _debounce.Start(); // typing: analyse once the text settles
    }

    [RelayCommand]
    private void Paste()
    {
        string text;
        try { text = Clipboard.ContainsText() ? Clipboard.GetText().Trim() : ""; }
        catch (System.Runtime.InteropServices.COMException) { text = ""; } // another app holds the clipboard
        if (text.Length == 0) { Notice = Loc.T("err.clipboardempty"); return; }
        TakeLink(text);
    }

    /// <summary>A download is running on screen: a newly copied link must not replace it.</summary>
    public bool IsBusy => State == ScreenState.Working;

    /// <summary>The link the shown media belongs to.</summary>
    public string? ShownLink => HasMedia ? _analyzed : null;

    /// <summary>Puts a link in the box and reads it at once (Paste, and a link copied while the app runs).</summary>
    public void TakeLink(string text)
    {
        _analyzed = null;
        _taking = true;
        try { Url = text; } finally { _taking = false; }
        _debounce.Stop();
        _ = AnalyzeAsync();
    }

    /// <summary>Shows media that was already analysed (from a popup) without reading the link again.</summary>
    public void Show(string url, MediaInfo info)
    {
        if (IsBusy) return;
        Clear();
        _analyzed = url;
        _info = info;
        DescribeMedia();
        State = ScreenState.Ready;
        Url = url; // same link as the shown media: not read again
    }

    /// <summary>A copied link that could not be read: the same words and actions as in its popup, without reading it twice.</summary>
    public void ShowFailure(string url, Failure failure)
    {
        if (IsBusy) return;
        Clear();
        _analyzed = null;
        _info = null;
        State = ScreenState.Empty;
        _taking = true;
        try { Url = url; } finally { _taking = false; }
        Failure = failure;
    }

    private void Clear()
    {
        _debounce.Stop();
        _cts?.Cancel();
        Job = null; Failure = null; Notice = null; _failed = null;
    }

    private async Task AnalyzeAsync(string? browser = null)
    {
        var links = UrlText.Extract(Url);
        if (links.Count == 0) return;
        var url = links[0];
        Clear(); // a new link replaces the old one on screen; a running download keeps going
        var cts = _cts = new CancellationTokenSource();
        State = ScreenState.Analyzing;
        try
        {
            var info = await LinkReader.ReadAsync(url, cts.Token, browser);
            if (cts.IsCancellationRequested) return;
            _analyzed = url;
            _info = info;
            DescribeMedia();
            State = ScreenState.Ready;
        }
        catch (OperationCanceledException) { }
        catch (AnalyzeException e) when (!cts.IsCancellationRequested)
        {
            _info = null;
            State = ScreenState.Empty;
            Failure = new Failure(FailStage.Read, e.Code, e.Message);
        }
        catch (AnalyzeException) { } // another link took its place
    }

    /// <summary>Stops reading the link, at once: the engine is ended and the empty screen comes back.</summary>
    [RelayCommand] private void CancelReading() { if (IsAnalyzing) Url = ""; }

    /// <summary>The × in the link slot: back to the empty screen. While a download runs its own Cancel is the way out.</summary>
    [RelayCommand(CanExecute = nameof(CanClear))]
    private void ClearLink()
    {
        Clear();
        _analyzed = null;
        _info = null;
        Url = "";
        State = ScreenState.Empty;
    }

    public bool CanClear => !IsBusy;

    protected override string? FailedUrl => _failed?.Request.Url ?? UrlText.Extract(Url).FirstOrDefault();

    /// <summary>Retry: the download again as it was asked for, or only the reading of the link.</summary>
    protected override Task AgainAsync(string? browser)
    {
        if (_failed is not { IsFinished: true } f || State != ScreenState.Ready) return AnalyzeAsync(browser);
        _failed = null;
        Failure = null;
        Job = Requeue(f, browser);
        State = ScreenState.Working;
        DescribeJob(); // it may have ended already, retried from its popup
        return Task.CompletedTask;
    }

    /// <summary>
    /// A failed download again, as it was asked for (link, kind, quality, format, folder); what was already downloaded is
    /// kept and continued. Retried from two places (the screen and its popup) it is still one download.
    /// </summary>
    public static DownloadJob Requeue(DownloadJob old, string? browser = null)
    {
        if (old.RetriedAs is { } again) return again.Status is JobStatus.Failed or JobStatus.Cancelled ? Requeue(again, browser) : again;
        var cookies = browser ?? old.Request.CookiesFromBrowser ?? SiteSignIn.CookiesFor(old.Platform.Id);
        return old.RetriedAs = Services.Queue.Enqueue(old.Request with { CookiesFromBrowser = cookies }, j =>
        {
            j.Title = old.Title; j.Uploader = old.Uploader; j.ThumbnailUrl = old.ThumbnailUrl; j.Duration = old.Duration;
            j.MediaId = old.MediaId; j.FormatLabel = old.FormatLabel;
        });
    }

    /// <summary>Card text for the analysed media, in the current language.</summary>
    private void DescribeMedia()
    {
        if (_info is not { } info) return;
        var f = Facts(info, info.WebpageUrl.Length > 0 ? info.WebpageUrl : _analyzed ?? Url);
        Shape = f.Shape; Title = f.Title; Uploader = f.Uploader; ThumbnailUrl = f.ThumbnailUrl; PlatformId = f.PlatformId; DurationText = f.DurationText;
        IsHdr = f.IsHdr; ResolutionText = f.ResolutionText; ResolutionBadge = f.ResolutionBadge; FpsText = f.FpsText;
        HasVideo = f.HasVideo; HasAudio = f.HasAudio;
        VideoHint = f.VideoHint; CompatNote = f.CompatNote; SizeText = f.SizeText; AudioHint = f.AudioHint; Note = f.Note; VideoTag = f.VideoTag; AudioTag = f.AudioTag;
    }

    /// <summary>What the card (and a "video found" notification) says about analysed media, with the current settings and language.</summary>
    public static MediaFacts Facts(MediaInfo info, string link)
    {
        var s = Services.S;
        var platformId = Platform.Detect(link).Id;
        var cap = s.DefaultMaxHeight;
        var video = info.VideoUpTo(cap);
        var h = video.Count > 0 ? video.Max(f => f.Lines!.Value) : (int?)null;
        var top = video.Where(f => f.Lines == h).ToList();
        var fps = top.Count > 0 ? (int)Math.Round(top.Max(f => f.Fps ?? 0)) : 0;
        var hdr = top.Any(f => f.DynamicRange is { } d && d != "SDR");
        var (bytes, est) = info.EstimateSize(cap, audioOnly: false);
        static string Tag(int lines, int rate) => $"{lines}p" + (rate > 30 ? rate.ToString(System.Globalization.CultureInfo.InvariantCulture) : "");
        var tag = h is { } t ? Tag(t, fps) : null;
        var videoHint = h is { } q // some sites (older Facebook videos) do not say the resolution
            ? Loc.F("ui.video.sub", Tag(q, fps) + (hdr ? " HDR" : ""))
            : Loc.T("ui.q.best");
        if (s.VideoCompatible)
        {
            // say what will really arrive: the best H.264 the site offers, or a conversion when it offers none
            var compat = video.Where(f => f.IsH264).ToList();
            var codecsKnown = video.Any(f => f.VCodec is not null);
            if (compat.Count > 0)
            {
                var hc = compat.Max(f => f.Lines!.Value);
                var fc = (int)Math.Round(compat.Where(f => f.Lines == hc).Max(f => f.Fps ?? 0));
                tag = Tag(hc, fc);
                videoHint = Loc.F("ui.video.compat", tag)
                    + (hc < h ? " " + Loc.F("ui.compat.lower", $"{h}p") : "");
                (bytes, est) = info.EstimateSize(cap, audioOnly: false, f => f.IsH264);
            }
            else videoHint = Loc.T(codecsKnown ? "ui.video.compat.convert" : "ui.video.compat.plain");
        }
        if (!info.MayHaveVideo) videoHint = Loc.T("ui.novideo");
        return new MediaFacts(info.Title, info.Uploader, BestThumbnail(info, link), platformId, Fmt.Duration(info.Duration),
            h switch { >= 4320 => "8K", >= 2160 => "4K", >= 1440 => "2K", >= 1080 => "Full HD", >= 720 => "HD", { } x => $"{x}p", _ => null },
            h is { } hh ? $"{hh}p" : null, fps > 0 ? Loc.F("ui.fps", fps) : null, hdr, bytes is null ? null : Fmt.Size(bytes, est),
            videoHint, info.MayHaveVideo ? tag : null, s.VideoCompatible && info.MayHaveVideo ? videoHint : null, info.MayHaveAudio ? Loc.F("ui.audio.sub", s.DefaultAudioFormat.ToUpperInvariant()) : Loc.T("ui.noaudio"), info.MayHaveAudio ? s.DefaultAudioFormat.ToUpperInvariant() : null,
            !info.MayHaveVideo ? Loc.T("ui.novideo") : !info.MayHaveAudio ? Loc.T("ui.noaudio")
                : platformId == "tiktok" ? Loc.T(info.HasUnwatermarkedVideo ? "tiktok.nowm" : "tiktok.onlywm") : null, info.MayHaveVideo, info.MayHaveAudio, ShapeOf(info));
    }

    private static double ShapeOf(MediaInfo info) =>
        info.Formats.LastOrDefault(f => f is { HasVideo: true, Width: > 0, Height: > 0 }) is { } v ? (double)v.Width!.Value / v.Height!.Value : 16 / 9.0;

    /// <summary>YouTube: the full-size picture from its image server (the one yt-dlp reports is often WebP or small); ThumbLoader knows what to take when it is missing.</summary>
    private static string? BestThumbnail(MediaInfo info, string link) =>
        YtDlpClient.YouTubeId(link) is { } id ? $"https://i.ytimg.com/vi/{id}/{(ShapeOf(info) < 1 ? "oardefault" : "maxresdefault")}.jpg" : info.Thumbnail;

    [RelayCommand(CanExecute = nameof(HasVideo))] private void DownloadVideo() => Start(audio: false);
    [RelayCommand(CanExecute = nameof(HasAudio))] private void DownloadAudio() => Start(audio: true);

    private void Start(bool audio)
    {
        if (_info is not { } info || State != ScreenState.Ready) return;
        Notice = null;
        _failed = null;
        try { Job = Enqueue(info, _analyzed!, audio); }
        catch (ArgumentException e) { Failure = new Failure(FailStage.Start, ErrorCode.Unknown, e.Message); return; } // a refused option in the settings
        Failure = null;
        State = ScreenState.Working;
    }

    /// <summary>Starts a download of analysed media with the user's current choices (the screen's buttons and the popup's).</summary>
    public static DownloadJob Enqueue(MediaInfo info, string analyzed, bool audio)
    {
        var s = Services.S;
        var link = info.WebpageUrl.Length > 0 ? info.WebpageUrl : analyzed;
        var platformId = Platform.Detect(link).Id;
        var r = s.NewRequest(link) with
        {
            Kind = audio ? DownloadKind.AudioOnly : DownloadKind.VideoAudio,
            MaxHeight = s.DefaultMaxHeight, Container = s.DefaultContainer, AudioFormat = s.DefaultAudioFormat, AudioQuality = "0",
            Compatible = !audio && s.VideoCompatible,
            CookiesFromBrowser = info.CookiesFrom, Engine = info.Engine, NoPlaylist = true, PreferNoWatermark = true,
            InfoJsonPath = MediaCache.JsonFile(info), // starts from the analysis instead of reading the site again
        };
        return Services.Queue.Enqueue(r, j =>
        {
            j.Title = info.Title; j.Uploader = info.Uploader; j.ThumbnailUrl = BestThumbnail(info, link); j.Duration = info.Duration;
            j.MediaId = $"{platformId}:{info.Id}"; j.FormatLabel = audio ? "{kind.AudioOnly}" : "{kind.VideoAudio}";
        });
    }

    partial void OnJobChanged(DownloadJob? oldValue, DownloadJob? newValue)
    {
        if (oldValue is not null) oldValue.PropertyChanged -= OnJobProperty;
        if (newValue is not null) newValue.PropertyChanged += OnJobProperty;
        DescribeJob();
    }

    private void OnJobProperty(object? sender, PropertyChangedEventArgs e) =>
        Application.Current.Dispatcher.BeginInvoke(DescribeJob); // progress arrives on the engine's thread

    private void DescribeJob()
    {
        if (Job is not { } j) { Percent = 0; PercentText = null; StageText = null; BytesText = SpeedText = EtaText = null; return; }
        var now = Progress(j);
        IsProcessing = now.IsProcessing;
        Percent = now.Percent; PercentText = now.PercentText; StageText = now.StageText;
        BytesText = now.BytesText; SpeedText = now.SpeedText; EtaText = now.EtaText;

        if (j.Status is JobStatus.Completed or JobStatus.Skipped)
        {
            SavedName = j.OutputPath is { } f ? Path.GetFileName(f) : j.Title;
            SavedWhere = Loc.F("ui.saved", ShortFolder(j.OutputPath is { } p ? Path.GetDirectoryName(p) : j.Request.OutputDirectory));
            if (State == ScreenState.Working) State = ScreenState.Done;
        }
        else if (j.Status is JobStatus.Failed or JobStatus.Cancelled && State == ScreenState.Working)
        {
            State = ScreenState.Ready; // the buttons come back so the user can try again
            if (j.Status == JobStatus.Cancelled) { Notice = Loc.T("ui.cancelled"); return; }
            _failed = j; // Retry repeats this download: same link, kind and quality
            Failure = new Failure(j.FailedAt, j.Error, j.ErrorText);
        }
    }

    /// <summary>A download's progress in words: the screen and the popup show the same lines.</summary>
    public static JobFacts Progress(DownloadJob j)
    {
        var processing = j.Status == JobStatus.Processing;
        var percent = processing ? 100 : j.Percent ?? 0;
        var stage = j.Waiting ? Loc.T("ui.waiting") : j.Status switch
        {
            JobStatus.Queued => Loc.T("ui.starting"),
            JobStatus.Processing => j.Stage switch
            {
                "Merger" => Loc.T("ui.merging"),
                "ExtractAudio" => Loc.T("ui.converting"),
                YtDlpClient.CompatibilityStage => Loc.T("ui.compat.converting"),
                _ => Loc.T("ui.finishing"),
            },
            _ => Loc.T(j.Request.Kind == DownloadKind.AudioOnly ? "ui.dl.audio" : "ui.dl.video"),
        };
        var bytes = j.TotalBytes is { } t && t > 0 ? Loc.F("ui.of", Fmt.Size(j.DownloadedBytes), Fmt.Size(t, j.TotalIsEstimate)) : j.DownloadedBytes > 0 ? Fmt.Size(j.DownloadedBytes) : null;
        return new JobFacts(processing, percent, $"{Math.Floor(percent).ToString(Loc.Culture)}%", stage, bytes,
            processing ? null : Fmt.Speed(j.Speed) is { Length: > 0 } sp ? sp : null,
            processing ? null : Fmt.Eta(j.Eta) is { Length: > 0 } et ? et : null);
    }

    /// <summary>"Downloads › ZLM" instead of a long path.</summary>
    private static string ShortFolder(string? dir)
    {
        if (string.IsNullOrEmpty(dir)) return "";
        var parts = dir.TrimEnd(Path.DirectorySeparatorChar).Split(Path.DirectorySeparatorChar);
        // left-to-right marks around it (WPF ignores LRE/PDF), so a name like ".testdata" keeps its dot in Arabic text
        return "\u200E" + (parts.Length >= 2 ? $"{parts[^2]} › {parts[^1]}" : dir) + "\u200E";
    }

    [RelayCommand] private void Cancel() { if (Job is { } j) Services.Queue.Cancel(j); }

    [RelayCommand]
    private void OpenFile()
    {
        if (Job?.OutputPath is { } f && File.Exists(f)) Ui.Open(f); else Ui.Error(Loc.T("err.filegone"));
    }

    [RelayCommand] private void OpenFolder() => Ui.ShowInFolder(Job?.OutputPath ?? Services.S.DownloadFolder);

    private void UpdateOthers()
    {
        var others = Services.Queue.Jobs.Count(j => !j.IsFinished && j != Job);
        OthersText = others > 0 ? Loc.F("ui.others", others) : null;
    }
}
