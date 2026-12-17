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
    string? ResolutionText, string? FpsText, bool IsHdr, string? SizeText, string VideoHint, string? CompatNote, string AudioHint, string? Note);

/// <summary>
/// The one screen, shared by every design: paste → automatic analysis → two download buttons → progress → open.
/// Designs only bind to this; they hold no logic. Nothing is kept after the app closes.
/// </summary>
public sealed partial class ScreenViewModel : ObservableObject
{
    private readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private int _typed; // length of the link box text at the last change
    private bool _taking;
    private DownloadJob? _failed; // the screen's last download, when it failed
    private CancellationTokenSource? _cts;
    private string? _analyzed;      // the link the shown media belongs to
    private string? _cookies;       // browser name, only after the user chose it for this link
    private MediaInfo? _info;

    public ScreenViewModel()
    {
        _debounce.Tick += (_, _) => { _debounce.Stop(); _ = AnalyzeAsync(); };
        Services.Queue.ActiveCountChanged += () => Application.Current.Dispatcher.BeginInvoke(UpdateOthers);
        Loc.Changed += () => { DescribeMedia(); DescribeJob(); UpdateOthers(); };
        Services.Settings.Changed += _ => Application.Current.Dispatcher.BeginInvoke(DescribeMedia); // quality choice changes the button's line
    }

    [ObservableProperty] public partial string Url { get; set; } = "";
    [ObservableProperty] public partial ScreenState State { get; set; }
    [ObservableProperty] public partial string? Error { get; set; }
    [ObservableProperty] public partial bool CanUseCookies { get; set; }
    [ObservableProperty] public partial bool CanRetry { get; set; }

    // the media
    [ObservableProperty] public partial string? Title { get; set; }
    [ObservableProperty] public partial string? Uploader { get; set; }
    [ObservableProperty] public partial string? ThumbnailUrl { get; set; }
    [ObservableProperty] public partial string? PlatformId { get; set; }
    [ObservableProperty] public partial string? DurationText { get; set; }
    [ObservableProperty] public partial string? ResolutionBadge { get; set; }  // 4K, Full HD, 720p
    [ObservableProperty] public partial string? ResolutionText { get; set; }   // 2160p
    [ObservableProperty] public partial string? FpsText { get; set; }
    [ObservableProperty] public partial bool IsHdr { get; set; }
    [ObservableProperty] public partial string? SizeText { get; set; }
    [ObservableProperty] public partial string? VideoHint { get; set; }
    [ObservableProperty] public partial string? AudioHint { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }             // TikTok watermark note
    [ObservableProperty] public partial string? CompatNote { get; set; }       // what "maximum compatibility" will give, for designs without a line under the button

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

    public bool IsStart => State is ScreenState.Empty or ScreenState.Analyzing;
    public bool IsAnalyzing => State == ScreenState.Analyzing;
    public bool HasMedia => State is ScreenState.Ready or ScreenState.Working or ScreenState.Done;
    public bool IsReady => State == ScreenState.Ready;
    public bool IsWorking => State == ScreenState.Working;
    public bool IsDone => State == ScreenState.Done;
    public bool HasUrl => Url.Length > 0;

    partial void OnStateChanged(ScreenState value)
    {
        foreach (var p in new[] { nameof(IsStart), nameof(IsAnalyzing), nameof(HasMedia), nameof(IsReady), nameof(IsWorking), nameof(IsDone) }) OnPropertyChanged(p);
    }

    partial void OnUrlChanged(string value)
    {
        OnPropertyChanged(nameof(HasUrl));
        _debounce.Stop();
        var pasted = value.Length - _typed > 1; // a paste lands as one change; typing comes a character at a time
        _typed = value.Length;
        if (_taking) return; // TakeLink reads it itself
        var links = UrlText.Extract(value);
        if (links.Count == 0)
        {
            if (string.IsNullOrWhiteSpace(value)) { Error = null; if (State is ScreenState.Analyzing) { _cts?.Cancel(); State = ScreenState.Empty; } }
            else Error = Loc.T("err.InvalidUrl");
            return;
        }
        if (links[0] == _analyzed && HasMedia) return; // same link: keep what is shown
        if (pasted) { _ = AnalyzeAsync(); return; }
        _debounce.Start(); // typing: analyse once the text settles
    }

    [RelayCommand]
    private void Paste()
    {
        string text;
        try { text = Clipboard.ContainsText() ? Clipboard.GetText().Trim() : ""; }
        catch (System.Runtime.InteropServices.COMException) { text = ""; } // another app holds the clipboard
        if (text.Length == 0) { Error = Loc.T("err.clipboardempty"); return; }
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

    /// <summary>Shows media that was already analysed (from a notification) without reading the link again.</summary>
    public void Show(string url, MediaInfo info)
    {
        if (IsBusy) return;
        _debounce.Stop();
        _cts?.Cancel();
        _cookies = null;
        Job = null; Error = null; CanUseCookies = false; CanRetry = false; _failed = null;
        _analyzed = url;
        _info = info;
        DescribeMedia();
        State = ScreenState.Ready;
        Url = url; // same link as the shown media: not read again
    }

    private async Task AnalyzeAsync()
    {
        var links = UrlText.Extract(Url);
        if (links.Count == 0) return;
        var url = links[0];
        _cts?.Cancel();
        var cts = _cts = new CancellationTokenSource();
        if (url != _analyzed) _cookies = null;
        Error = null; CanUseCookies = false; CanRetry = false; _failed = null;
        Job = null; // a new link replaces the old one on screen; a running download keeps going
        State = ScreenState.Analyzing;
        try
        {
            var s = Services.S;
            var info = _cookies is null ? MediaCache.Get(url) : null; // read moments ago (a copied link's popup): not read again
            info ??= await Task.Run(() => Services.YtDlp.AnalyzeAsync(url, cts.Token, s.Proxy, s.ForceIpVersion, _cookies));
            if (cts.IsCancellationRequested) return;
            MediaCache.Put(url, info);
            if (info.IsPlaylist) { Fail(Loc.T("ui.playlist")); return; }
            _analyzed = url;
            _info = info;
            DescribeMedia();
            State = ScreenState.Ready;
        }
        catch (AnalyzeException e) when (!cts.IsCancellationRequested)
        {
            Fail(Ui.ErrorText(e.Code, e.Message));
            CanUseCookies = e.Code is ErrorCode.LoginRequired or ErrorCode.BotCheck or ErrorCode.Private && _cookies is null;
            CanRetry = e.Code is ErrorCode.Network or ErrorCode.RateLimited or ErrorCode.BotCheck or ErrorCode.Unknown;
            FileLog.Info($"Analyze failed ({e.Code})");
        }
        catch (OperationCanceledException) { }
        catch (Exception e) when (!cts.IsCancellationRequested && e is System.ComponentModel.Win32Exception or IOException or System.Text.Json.JsonException)
        {
            Fail(Loc.F("err.engine", e.Message));
            FileLog.Error("Analyze", e);
        }
    }

    private void Fail(string message)
    {
        _info = null;
        Error = message;
        State = ScreenState.Empty;
    }

    [RelayCommand]
    private Task Retry()
    {
        if (_failed is { IsFinished: true } f && State == ScreenState.Ready)
        {
            _failed = null;
            CanRetry = false;
            try { Job = Requeue(f); } catch (ArgumentException e) { Error = e.Message; return Task.CompletedTask; }
            Error = null;
            State = ScreenState.Working;
            return Task.CompletedTask;
        }
        _analyzed = null;
        return AnalyzeAsync();
    }

    /// <summary>A failed download again, as it was asked for (link, kind, quality, format, folder); what was already downloaded is kept and continued.</summary>
    public static DownloadJob Requeue(DownloadJob old) => Services.Queue.Enqueue(old.Request, j =>
    {
        j.Title = old.Title; j.Uploader = old.Uploader; j.ThumbnailUrl = old.ThumbnailUrl; j.Duration = old.Duration;
        j.MediaId = old.MediaId; j.FormatLabel = old.FormatLabel;
    });

    [RelayCommand]
    private async Task UseCookiesAsync()
    {
        _cookies = Views.CookiesDialog.Ask();
        if (_cookies is not null) { _analyzed = null; await AnalyzeAsync(); }
    }

    /// <summary>Card text for the analysed media, in the current language.</summary>
    private void DescribeMedia()
    {
        if (_info is not { } info) return;
        var f = Facts(info, info.WebpageUrl.Length > 0 ? info.WebpageUrl : _analyzed ?? Url);
        Title = f.Title; Uploader = f.Uploader; ThumbnailUrl = f.ThumbnailUrl; PlatformId = f.PlatformId; DurationText = f.DurationText;
        IsHdr = f.IsHdr; ResolutionText = f.ResolutionText; ResolutionBadge = f.ResolutionBadge; FpsText = f.FpsText;
        VideoHint = f.VideoHint; CompatNote = f.CompatNote; SizeText = f.SizeText; AudioHint = f.AudioHint; Note = f.Note;
    }

    /// <summary>What the card (and a "video found" notification) says about analysed media, with the current settings and language.</summary>
    public static MediaFacts Facts(MediaInfo info, string link)
    {
        var s = Services.S;
        var platformId = Platform.Detect(link).Id;
        var cap = s.DefaultMaxHeight;
        var video = info.Formats.Where(f => f.HasVideo && f.Height is > 0 && (cap is null || f.Height <= cap)).ToList();
        var h = video.Count > 0 ? video.Max(f => f.Height!.Value) : (int?)null;
        var top = video.Where(f => f.Height == h).ToList();
        var fps = top.Count > 0 ? (int)Math.Round(top.Max(f => f.Fps ?? 0)) : 0;
        var hdr = top.Any(f => f.DynamicRange is { } d && d != "SDR");
        var (bytes, est) = info.EstimateSize(cap, audioOnly: false);
        var videoHint = h is { } q // some sites (older Facebook videos) do not say the resolution
            ? Loc.F("ui.video.sub", $"{q}p" + (fps > 30 ? fps.ToString(System.Globalization.CultureInfo.InvariantCulture) : "") + (hdr ? " HDR" : ""))
            : Loc.T("ui.q.best");
        if (s.VideoCompatible)
        {
            // say what will really arrive: the best H.264 the site offers, or a conversion when it offers none
            var compat = video.Where(f => f.IsH264).ToList();
            var codecsKnown = video.Any(f => f.VCodec is not null);
            if (compat.Count > 0)
            {
                var hc = compat.Max(f => f.Height!.Value);
                var fc = (int)Math.Round(compat.Where(f => f.Height == hc).Max(f => f.Fps ?? 0));
                videoHint = Loc.F("ui.video.compat", $"{hc}p" + (fc > 30 ? fc.ToString(System.Globalization.CultureInfo.InvariantCulture) : ""))
                    + (hc < h ? " " + Loc.F("ui.compat.lower", $"{h}p") : "");
                (bytes, est) = info.EstimateSize(cap, audioOnly: false, f => f.IsH264);
            }
            else videoHint = Loc.T(codecsKnown ? "ui.video.compat.convert" : "ui.video.compat.plain");
        }
        return new MediaFacts(info.Title, info.Uploader, BestThumbnail(info, link), platformId, Fmt.Duration(info.Duration),
            h switch { >= 4320 => "8K", >= 2160 => "4K", >= 1440 => "2K", >= 1080 => "Full HD", >= 720 => "HD", { } x => $"{x}p", _ => null },
            h is { } hh ? $"{hh}p" : null, fps > 0 ? Loc.F("ui.fps", fps) : null, hdr, bytes is null ? null : Fmt.Size(bytes, est),
            videoHint, s.VideoCompatible ? videoHint : null, Loc.F("ui.audio.sub", s.DefaultAudioFormat.ToUpperInvariant()),
            platformId == "tiktok" ? Loc.T(info.HasUnwatermarkedVideo ? "tiktok.nowm" : "tiktok.onlywm") : null);
    }

    /// <summary>YouTube: the full-size picture from its image server (the one yt-dlp reports is often WebP or small).</summary>
    private static string? BestThumbnail(MediaInfo info, string link) =>
        YtDlpClient.YouTubeId(link) is { } id ? $"https://i.ytimg.com/vi/{id}/maxresdefault.jpg" : info.Thumbnail;

    [RelayCommand] private void DownloadVideo() => Start(audio: false);
    [RelayCommand] private void DownloadAudio() => Start(audio: true);

    private void Start(bool audio)
    {
        if (_info is not { } info || State != ScreenState.Ready) return;
        try { Job = Enqueue(info, _analyzed!, audio, _cookies); }
        catch (ArgumentException e) { Error = e.Message; return; }
        Error = null;
        State = ScreenState.Working;
    }

    /// <summary>Starts a download of analysed media with the user's current choices (the screen's buttons and the popup's).</summary>
    public static DownloadJob Enqueue(MediaInfo info, string analyzed, bool audio, string? cookies)
    {
        var s = Services.S;
        var link = info.WebpageUrl.Length > 0 ? info.WebpageUrl : analyzed;
        var platformId = Platform.Detect(link).Id;
        var r = s.NewRequest(link) with
        {
            Kind = audio ? DownloadKind.AudioOnly : DownloadKind.VideoAudio,
            MaxHeight = s.DefaultMaxHeight, Container = s.DefaultContainer, AudioFormat = s.DefaultAudioFormat, AudioQuality = "0",
            Compatible = !audio && s.VideoCompatible,
            CookiesFromBrowser = cookies, NoPlaylist = true, PreferNoWatermark = true,
            InfoJsonPath = cookies is null ? MediaCache.JsonFile(info) : null, // starts from the analysis instead of reading the site again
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
            Error = j.Status == JobStatus.Cancelled ? Loc.T("ui.cancelled") : Ui.ErrorText(j.Error, j.ErrorText);
            _failed = j.Status == JobStatus.Failed ? j : null; // Retry repeats this download: same link, kind and quality
            CanRetry = _failed is not null;
            CanUseCookies = j.Error is ErrorCode.LoginRequired or ErrorCode.BotCheck or ErrorCode.Private && _cookies is null;
        }
    }

    /// <summary>A download's progress in words: the screen and the popup show the same lines.</summary>
    public static JobFacts Progress(DownloadJob j)
    {
        var processing = j.Status == JobStatus.Processing;
        var percent = processing ? 100 : j.Percent ?? 0;
        var stage = j.Status switch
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
