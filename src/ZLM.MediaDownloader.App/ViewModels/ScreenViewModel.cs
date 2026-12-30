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
    string? ResolutionText, string? FpsText, bool IsHdr, string? SizeText, string VideoHint, string? VideoTag, string? CompatNote, string AudioHint, string? AudioTag, string? Note, bool HasVideo, bool HasAudio, double Shape)
{
    /// <summary>A photo: "1080 × 1350".</summary>
    public string? DimensionsText { get; init; }
}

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
    private int _at; // the item of a set that is shown

    /// <summary>What the picture and the keys are about: the media itself, or one item of a set.</summary>
    private MediaInfo? Shown => _info is { Items.Count: > 0 } set ? set.Items[_at] : _info;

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

    // an Instagram photo, or a set of photos and videos
    [ObservableProperty] public partial bool IsPhoto { get; set; }
    [ObservableProperty] public partial bool IsSet { get; set; }
    [ObservableProperty] public partial bool ThreeKeys { get; set; }           // a video in a set: video, sound and the set
    [ObservableProperty] public partial string? DimensionsText { get; set; }
    [ObservableProperty] public partial string? KindText { get; set; }
    [ObservableProperty] public partial string? SetText { get; set; }          // 4 photos, 1 video
    [ObservableProperty] public partial string? SetCount { get; set; }         // 5, on the set key
    [ObservableProperty] public partial string? Counter { get; set; }          // 3 / 5
    [ObservableProperty] public partial bool IsVideoItem { get; set; }
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(NextCommand))] public partial bool HasNext { get; set; }
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(PreviousCommand))] public partial bool HasPrevious { get; set; }
    /// <summary>A set that was not saved whole: how many are there, which one is not, and why.</summary>
    [ObservableProperty] public partial string? PartText { get; set; }
    /// <summary>In the place of "Saved to": <see cref="PartText"/>, or that the sound was saved without being cleaned.</summary>
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsWhole))] public partial string? AlertText { get; set; }
    public bool IsWhole => AlertText is null;
    [ObservableProperty] public partial string? LeftCount { get; set; }
    [ObservableProperty] public partial bool IsSetJob { get; set; }
    [ObservableProperty] public partial string? OpenText { get; set; }

    // a YouTube video's own picture. The two keys take turns: under them the picture, and beside a running or finished download the other two
    [ObservableProperty] public partial bool IsPictureOnly { get; set; }        // the video could not be read, its picture is public all the same
    [ObservableProperty] public partial bool IsPictureJob { get; set; }         // what is downloaded is a photo or a picture
    [ObservableProperty] public partial string? PictureTag { get; set; }        // 1280×720, as measured
    [ObservableProperty] public partial bool MoreVideo { get; set; }
    [ObservableProperty] public partial bool MoreAudio { get; set; }
    [ObservableProperty] public partial bool MorePicture { get; set; }
    [ObservableProperty] public partial bool HasMore { get; set; }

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
        UpdateArrows();
        UpdateMore();
        foreach (var c in new IRelayCommand[] { ClearLinkCommand, DownloadVideoCommand, DownloadAudioCommand, DownloadPictureCommand }) c.NotifyCanExecuteChanged();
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
        _at = 0;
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
        _ = OfferPictureAsync(url, failure, (_cts = new CancellationTokenSource()).Token);
    }

    /// <summary>The video could not be read, but its picture is on YouTube's public servers: that one can still be downloaded.</summary>
    private async Task OfferPictureAsync(string url, Failure failure, CancellationToken ct)
    {
        if (await PictureOnlyAsync(url, failure) is not { } picture || ct.IsCancellationRequested || State != ScreenState.Empty || Failure != failure) return;
        _analyzed = url;
        _info = picture;
        _at = 0;
        DescribeMedia();
        State = ScreenState.Ready;
    }

    /// <summary>Null when there is none, or when the video itself is not for everyone: then its picture is not offered either.</summary>
    public static async Task<MediaInfo?> PictureOnlyAsync(string url, Failure failure) =>
        failure.Code is ErrorCode.BotCheck or ErrorCode.RateLimited or ErrorCode.SiteChanged or ErrorCode.SiteDown or ErrorCode.Expired or ErrorCode.FormatMissing or ErrorCode.EngineMissing or ErrorCode.EngineBroken or ErrorCode.Unknown
        && YtDlpClient.YouTubeId(url) is { } id && (await ThumbLoader.PicturesAsync(id, null)).Count > 0
            ? new MediaInfo(id, id, null, null, null, "https://www.youtube.com/watch?v=" + id, "Youtube", false, [], [], [], [], null, false) { IsPictureOnly = true } : null;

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
            _at = 0;
            DescribeMedia();
            State = ScreenState.Ready;
        }
        catch (OperationCanceledException) { }
        catch (AnalyzeException e) when (!cts.IsCancellationRequested)
        {
            _info = null;
            State = ScreenState.Empty;
            Failure = new Failure(FailStage.Read, e.Code, e.Message);
            await OfferPictureAsync(url, Failure, cts.Token);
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
        if (_info is not { } post || Shown is not { } info) return;
        var f = Facts(info, info.WebpageUrl.Length > 0 ? info.WebpageUrl : _analyzed ?? Url);
        IsPhoto = info.IsPhoto; IsSet = post.Items.Count > 0; IsVideoItem = IsSet && !info.IsPhoto; ThreeKeys = IsVideoItem;
        KindText = IsSet ? Loc.T(info.IsPhoto ? "ui.kind.photo" : "ui.kind.video") : null;
        SetText = IsSet ? CountOf(post) : null;
        SetCount = IsSet ? post.Items.Count.ToString(Loc.Culture) : null;
        Counter = IsSet ? $"{_at + 1} / {post.Items.Count}" : null;
        DimensionsText = f.DimensionsText;
        IsPictureOnly = info.IsPictureOnly;
        UpdateArrows();
        // the frame keeps the first item's shape, so it does not jump from one to the next; three keys and four rows have no room for more
        if (IsSet) f = f with { Shape = ShapeOf(post.Items[0]), VideoTag = null, AudioTag = null, FpsText = null, SizeText = info.IsPhoto || f.DurationText is not { Length: > 0 } ? f.SizeText : null };
        if (info.IsPhoto && ThumbLoader.SizeOf(info.Thumbnail) is null) _ = MeasureAsync(info);
        if (IsSet && _at + 1 < post.Items.Count) _ = ThumbLoader.MeasureAsync(post.Items[_at + 1].Thumbnail); // the next one is there before it is asked for
        Shape = f.Shape; Title = f.Title; Uploader = f.Uploader; ThumbnailUrl = f.ThumbnailUrl; PlatformId = f.PlatformId; DurationText = f.DurationText;
        IsHdr = f.IsHdr; ResolutionText = f.ResolutionText; ResolutionBadge = f.ResolutionBadge; FpsText = f.FpsText;
        HasVideo = f.HasVideo; HasAudio = f.HasAudio;
        VideoHint = f.VideoHint; CompatNote = f.CompatNote; SizeText = f.SizeText; AudioHint = f.AudioHint; Note = f.Note; VideoTag = f.VideoTag; AudioTag = f.AudioTag;
        if (IsPictureOnly) Note = null;
        PictureTag = null;
        if (PictureId(info, _analyzed ?? Url) is { } id) _ = TagPictureAsync(info, id);
        UpdateMore();
    }

    /// <summary>In the background: the two other keys do not wait for it.</summary>
    private async Task TagPictureAsync(MediaInfo info, string id)
    {
        var tag = TagOf(await ThumbLoader.PicturesAsync(id, info.Json));
        if (Shown == info) PictureTag = tag;
    }

    public static string? TagOf(IReadOnlyList<PictureVersion> pictures) => pictures.Count > 0 ? $"{pictures[0].Width}\u200E×\u200E{pictures[0].Height}" : null; // the width first, also in an Arabic line

    /// <summary>The id of the YouTube video whose picture can be downloaded; null for every other site.</summary>
    public static string? PictureId(MediaInfo info, string analyzed) => YtDlpClient.YouTubeId(info.WebpageUrl) ?? YtDlpClient.YouTubeId(analyzed);

    /// <summary>Which of the three stand in the second row.</summary>
    public static (bool Video, bool Audio, bool Picture) More(MediaInfo? info, string analyzed, bool ready, DownloadKind? job) =>
        info is null || PictureId(info, analyzed) is null ? default
        : ready ? (false, false, true) : (info.MayHaveVideo && job is (DownloadKind.AudioOnly or DownloadKind.Thumbnail), info.MayHaveAudio && job is not (null or DownloadKind.AudioOnly), job is DownloadKind.VideoAudio or DownloadKind.AudioOnly);

    private void UpdateMore()
    {
        (MoreVideo, MoreAudio, MorePicture) = HasMedia ? More(Shown, _analyzed ?? "", IsReady, Job?.Request.Kind) : default;
        HasMore = MoreVideo || MoreAudio || MorePicture;
    }

    private async Task MeasureAsync(MediaInfo photo)
    {
        DimensionsText = "…";
        var size = await ThumbLoader.MeasureAsync(photo.Thumbnail);
        if (Shown != photo) return;
        if (size is null) DimensionsText = SizeText = null; else DescribeMedia();
    }

    /// <summary>"4 photos, 1 video".</summary>
    public static string CountOf(MediaInfo set) => Fmt.Items(set.Items.Count(i => i.IsPhoto), set.Items.Count(i => !i.IsPhoto));

    /// <summary>The set can be looked through at any time, except while one item of it is being downloaded.</summary>
    private void UpdateArrows()
    {
        var free = IsSet && HasMedia && (!IsWorking || IsSetJob);
        HasPrevious = free && _at > 0;
        HasNext = free && _at + 1 < _info!.Items.Count;
    }

    [RelayCommand(CanExecute = nameof(HasNext))] private void Next() => Go(1);
    [RelayCommand(CanExecute = nameof(HasPrevious))] private void Previous() => Go(-1);

    private void Go(int by)
    {
        _at += by;
        if (!IsSetJob) // what was said about the item before
        {
            Job = null; Failure = null; _failed = null; Notice = null;
            State = ScreenState.Ready;
        }
        DescribeMedia();
    }

    /// <summary>What the card (and a "video found" notification) says about analysed media, with the current settings and language.</summary>
    public static MediaFacts Facts(MediaInfo info, string link)
    {
        var s = Services.S;
        var platformId = Platform.Detect(link).Id;
        if (info.IsPhoto)
        {
            var size = ThumbLoader.SizeOf(info.Thumbnail);
            return new MediaFacts(info.Title, info.Uploader, info.Thumbnail, platformId, null, null, null, null, false, size is null ? null : Fmt.Size(size.Bytes),
                "", null, null, "", null, null, false, false, ShapeOf(info)) { DimensionsText = size is null ? null : $"{size.Width}\u200E × \u200E{size.Height}" }; // the width first, also in an Arabic line
        }
        var cap = s.DefaultMaxHeight;
        var video = info.VideoUpTo(cap);
        var h = video.Count > 0 ? video.Max(f => f.Lines!.Value) : (int?)null;
        var top = video.Where(f => f.Lines == h).ToList();
        var fps = top.Count > 0 ? (int)Math.Round(top.Max(f => f.Fps ?? 0)) : 0;
        var hdr = !s.VideoCompatible && top.Any(f => f.DynamicRange is { } d && d != "SDR"); // compatible = 8-bit SDR
        var (bytes, est) = info.EstimateSize(cap, audioOnly: false);
        static string Tag(int lines, int rate) => $"{lines}p" + (rate > 30 ? rate.ToString(System.Globalization.CultureInfo.InvariantCulture) : "");
        var tag = h is { } t ? Tag(t, fps) : null;
        var videoHint = h is { } q // some sites (older Facebook videos) do not say the resolution
            ? Loc.F("ui.video.sub", Tag(q, fps) + (hdr ? " HDR" : ""))
            : Loc.T("ui.q.best");
        if (s.VideoCompatible)
        {
            // say what will really arrive: the site's own H.264 when it has the full resolution and frame rate, a conversion when it does not
            if (top.Any(f => f.IsH264 && (int)Math.Round(f.Fps ?? 0) == fps))
            {
                videoHint = Loc.F("ui.video.compat", tag!);
                (bytes, est) = info.EstimateSize(cap, audioOnly: false, f => f.IsH264);
            }
            else if (video.Any(f => f.VCodec is not null)) (videoHint, bytes) = (Loc.T("ui.video.compat.convert"), null); // the size of the result is not known before
            else videoHint = Loc.T("ui.video.compat.plain");
        }
        if (!info.MayHaveVideo) videoHint = Loc.T("ui.novideo");
        return new MediaFacts(info.Title, info.Uploader, BestThumbnail(info, link), platformId, Fmt.Duration(info.Duration),
            h switch { >= 4320 => "8K", >= 2160 => "4K", >= 1440 => "2K", >= 1080 => "Full HD", >= 720 => "HD", { } x => $"{x}p", _ => null },
            h is { } hh ? $"{hh}p" : null, fps > 0 ? Loc.F("ui.fps", fps) : null, hdr, bytes is null ? null : Fmt.Size(bytes, est),
            videoHint, info.MayHaveVideo ? tag : null, s.VideoCompatible && info.MayHaveVideo ? videoHint : null, info.MayHaveAudio ? Loc.F("ui.audio.sub", s.DefaultAudioFormat.ToUpperInvariant()) : Loc.T("ui.noaudio"), info.MayHaveAudio ? s.DefaultAudioFormat.ToUpperInvariant() : null,
            !info.MayHaveVideo ? Loc.T("ui.novideo") : !info.MayHaveAudio ? Loc.T("ui.noaudio")
                : platformId == "tiktok" ? Loc.T(info.HasUnwatermarkedVideo ? "tiktok.nowm" : "tiktok.onlywm") : null, info.MayHaveVideo, info.MayHaveAudio, ShapeOf(info));
    }

    public static double ShapeOf(MediaInfo info) => info.IsPhoto ? ThumbLoader.SizeOf(info.Thumbnail) is { Height: > 0 } p ? (double)p.Width / p.Height : 0.8 :
        info.Formats.LastOrDefault(f => f is { HasVideo: true, Width: > 0, Height: > 0 }) is { } v ? (double)v.Width!.Value / v.Height!.Value : 16 / 9.0;

    /// <summary>YouTube: the full-size picture from its image server (the one yt-dlp reports is often WebP or small); ThumbLoader knows what to take when it is missing.</summary>
    private static string? BestThumbnail(MediaInfo info, string link) =>
        YtDlpClient.YouTubeId(link) is { } id ? $"https://i.ytimg.com/vi/{id}/{(ShapeOf(info) < 1 ? "oardefault" : "maxresdefault")}.jpg" : info.Thumbnail;

    private bool CanVideo => HasVideo && !IsBusy;
    private bool CanAudio => HasAudio && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanVideo))] private void DownloadVideo() => Start(audio: false);
    [RelayCommand(CanExecute = nameof(CanAudio))] private void DownloadAudio() => Start(audio: true);
    [RelayCommand(CanExecute = nameof(CanClear))] private void DownloadPicture() => Start(audio: false, picture: true);
    [RelayCommand] private void DownloadPhoto() => Start(audio: false);
    [RelayCommand] private void DownloadSet() => Start(audio: false, set: true);

    private void Start(bool audio, bool set = false, bool picture = false)
    {
        if ((set ? _info : Shown) is not { } info || State is not (ScreenState.Ready or ScreenState.Done)) return;
        Notice = null;
        _failed = null;
        try { Job = Enqueue(info, _analyzed!, audio, picture); }
        catch (ArgumentException e) { Failure = new Failure(FailStage.Start, ErrorCode.Unknown, e.Message); return; } // a refused option in the settings
        if (!info.IsPictureOnly || Failure is not { Stage: FailStage.Read }) Failure = null; // why there is no video stays, with its way back
        State = ScreenState.Working;
    }

    /// <summary>Tries again only what a set is missing.</summary>
    [RelayCommand]
    private void RetrySet()
    {
        if (Job is not { Status: JobStatus.Failed } old || !IsDone) return;
        Job = Requeue(old);
        State = ScreenState.Working;
        DescribeJob();
    }

    /// <summary>Starts a download of analysed media with the user's current choices (the screen's buttons and the popup's). A set goes into a folder of its own.</summary>
    public static DownloadJob Enqueue(MediaInfo info, string analyzed, bool audio, bool picture = false)
    {
        var r = Request(info, analyzed, audio, picture);
        if (info.Items.Count > 0)
        {
            var folder = Path.Combine(r.OutputDirectory, $"{PostDownloader.SafeName(info.Title)} [{PostDownloader.SafeName(info.Id)}]");
            r = r with
            {
                Kind = DownloadKind.Set, OutputDirectory = folder, SetSize = info.Items.Count, InfoJsonPath = null,
                Set = [.. info.Items.Select(i => Request(i, analyzed, audio: false) with { OutputDirectory = folder, OutputTemplate = $"{i.Item:00}.%(ext)s" })],
            };
        }
        return Services.Queue.Enqueue(r, j =>
        {
            j.Title = info.Title; j.Uploader = info.Uploader; j.ThumbnailUrl = BestThumbnail(info, r.Url); j.Duration = info.Duration;
            j.MediaId = $"{Platform.Detect(r.Url).Id}:{info.Id}"; j.FormatLabel = picture ? "{kind.Thumbnail}" : audio ? "{kind.AudioOnly}" : "{kind.VideoAudio}";
        });
    }

    private static DownloadRequest Request(MediaInfo info, string analyzed, bool audio, bool picture = false)
    {
        var s = Services.S;
        var link = info.WebpageUrl.Length > 0 ? info.WebpageUrl : analyzed;
        if (picture)
            return s.NewRequest(link) with
            {
                Kind = DownloadKind.Thumbnail, PhotoUrl = PictureId(info, analyzed) is { } id && ThumbLoader.PicturesAsync(id, info.Json) is { IsCompletedSuccessfully: true, Result: [var best, ..] } ? best.Url : null,
                OutputTemplate = PostDownloader.SafeName(info.Title, 100, info.Id) + ".%(ext)s",
            };
        if (info.IsPhoto)
            return s.NewRequest(link) with
            {
                Kind = DownloadKind.Photo, PhotoUrl = info.Thumbnail, Item = info.Item, CookiesFromBrowser = info.CookiesFrom,
                OutputTemplate = $"{PostDownloader.SafeName(info.Title)} [{PostDownloader.SafeName(info.Id)}].%(ext)s",
            };
        return s.NewRequest(link) with
        {
            Kind = audio ? DownloadKind.AudioOnly : DownloadKind.VideoAudio,
            MaxHeight = s.DefaultMaxHeight, Container = s.DefaultContainer, AudioFormat = s.DefaultAudioFormat, AudioQuality = "0",
            Compatible = !audio && s.VideoCompatible,
            CookiesFromBrowser = info.CookiesFrom, Engine = info.Engine, NoPlaylist = true, PreferNoWatermark = true,
            Item = info.Item,
            InfoJsonPath = info.Items.Count > 0 ? null : MediaCache.JsonFile(info), // starts from the analysis instead of reading the site again
        };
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
        PartText = AlertText = LeftCount = null;
        IsSetJob = Job?.Request.Kind == DownloadKind.Set;
        IsPictureJob = Job?.Request.Kind is DownloadKind.Photo or DownloadKind.Thumbnail;
        UpdateMore();
        OpenText = Loc.T(IsPictureJob ? "ui.openphoto" : "ui.open");
        if (Job is not { } j) { Percent = 0; PercentText = null; StageText = null; BytesText = SpeedText = EtaText = null; return; }
        var now = Progress(j);
        IsProcessing = now.IsProcessing;
        Percent = now.Percent; PercentText = now.PercentText; StageText = now.StageText;
        BytesText = now.BytesText; SpeedText = now.SpeedText; EtaText = now.EtaText;

        if (j.Status is JobStatus.Completed or JobStatus.Skipped)
        {
            SavedName = j.OutputPath is { } f ? Path.GetFileName(f) : j.Title;
            SavedWhere = IsSetJob && _info is { Items.Count: > 0 } set ? Loc.F(set.Items.Any(i => i.IsPhoto) ? "ui.saved.set" : "ui.saved.setv", CountOf(set), Short(set.Title)) : Loc.F("ui.saved", ShortFolder(j.OutputPath is { } p ? Path.GetDirectoryName(p) : j.Request.OutputDirectory));
            if (j.NotCleaned) AlertText = Loc.T("ui.unclean");
            if (State == ScreenState.Working) State = ScreenState.Done;
        }
        else if (Partly(j) is { } part && IsSet && State is ScreenState.Working or ScreenState.Done)
        {
            PartText = AlertText = part;
            LeftCount = j.Request.Set.Count.ToString(Loc.Culture);
            State = ScreenState.Done;
        }
        else if (j.Status is JobStatus.Failed or JobStatus.Cancelled && State == ScreenState.Working)
        {
            State = ScreenState.Ready; // the buttons come back so the user can try again
            if (j.Status == JobStatus.Cancelled) { Notice = Loc.T("ui.cancelled"); return; }
            _failed = j; // Retry repeats this download: same link, kind and quality
            Failure = new Failure(j.FailedAt, j.Error, j.ErrorText);
        }
    }

    /// <summary>A post's title in the middle of a sentence; the marks keep the quotes around it on their own sides, in whichever language it is, and on the line of the word they touch.</summary>
    private static string Short(string title)
    {
        if (title.Length > 45) title = title[..(char.IsHighSurrogate(title[43]) ? 43 : 44)].TrimEnd() + "…";
        var mark = Loc.IsRtl ? "\u200F" : "\u200E";
        return mark + (Loc.IsRtl ? "\u00A0" : "") + title + mark; // a no-break space: WPF would leave the opening mark alone at the end of a line
    }

    /// <summary>"4 of 5 saved. Item 3 did not download: the connection dropped." Null unless a set was saved in part.</summary>
    public static string? Partly(DownloadJob j)
    {
        var r = j.Request;
        var saved = r.SetSize - r.Set.Count;
        if (j.Status != JobStatus.Failed || r.Kind != DownloadKind.Set || saved <= 0) return null;
        return Loc.F(r.Set.Count == 1 ? "ui.part.item" : "ui.part.items", saved, r.SetSize, string.Join(Loc.IsRtl ? "، " : ", ", r.Set.Select(i => i.Item)), j.Error == ErrorCode.Network ? Loc.T("ui.part.net") : "");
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
            _ => Loc.T(j.Request.Kind switch { DownloadKind.AudioOnly => "ui.dl.audio", DownloadKind.Photo => "ui.dl.photo", DownloadKind.Thumbnail => "ui.dl.picture", DownloadKind.Set => "ui.dl.set", _ => "ui.dl.video" }),
        };
        var bytes = j.Request.Kind == DownloadKind.Set ? Loc.F("ui.of", j.ItemsDone, j.Request.Set.Count) : processing ? null : j.TotalBytes is { } t && t > 0 ? Loc.F("ui.of", Fmt.Size(j.DownloadedBytes), Fmt.Size(t, j.TotalIsEstimate)) : j.DownloadedBytes > 0 ? Fmt.Size(j.DownloadedBytes) : null;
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

    [RelayCommand] private void OpenFolder() => Ui.ShowInFolder(Job?.OutputPath ?? Job?.Request.OutputDirectory ?? Services.S.DownloadFolder);

    private void UpdateOthers()
    {
        var others = Services.Queue.Jobs.Count(j => !j.IsFinished && j != Job);
        OthersText = others > 0 ? Loc.F("ui.others", others) : null;
    }
}
