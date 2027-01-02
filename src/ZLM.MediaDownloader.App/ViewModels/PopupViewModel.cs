using System.ComponentModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZLM.MediaDownloader.Core;
using ZLM.MediaDownloader.Engines.YtDlp;
using ZLM.MediaDownloader.Localization;

namespace ZLM.MediaDownloader.App.ViewModels;

/// <summary>Reading: shown the moment a link is copied, filled in when yt-dlp has read it.</summary>
public enum PopupState { Found, Working, Done, Failed, Reading }

/// <summary>
/// One desktop popup: a copied link that is read in the background (Download video | Download audio → progress →
/// Open file | Open folder), or a download that ended while the window was out of sight. It acts only on its own link.
/// </summary>
public sealed partial class PopupViewModel : FailureHost
{
    private readonly CancellationTokenSource _gone = new();
    private MediaInfo? _info;
    private MediaInfo? _picture; // the video could not be read; only its public picture can be had

    /// <summary>A copied link, shown at once; <see cref="ReadAsync"/> fills it in.</summary>
    public PopupViewModel(string url)
    {
        Url = url;
        PlatformId = Platform.Detect(url).Id;
        Title = Loc.T("ui.reading");
        Facts = [];
        State = PopupState.Reading;
        Loc.Changed += Reword;
    }

    /// <summary>A download that is running or ended while nobody was looking.</summary>
    public PopupViewModel(DownloadJob job)
    {
        Url = job.Request.Url;
        Title = job.Title ?? Path.GetFileName(job.OutputPath) ?? job.Request.Url;
        ThumbnailUrl = job.ThumbnailUrl;
        PlatformId = Platform.Detect(job.Request.Url).Id;
        State = PopupState.Working;
        Facts = [];
        Job = job;
        Loc.Changed += Reword;
    }

    public string Url { get; }
    public string PlatformId { get; }
    [ObservableProperty] public partial string Title { get; set; }
    [ObservableProperty] public partial string? ThumbnailUrl { get; set; }
    [ObservableProperty] public partial double Shape { get; set; } = 1;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(FactsText))] public partial IReadOnlyList<string> Facts { get; set; }

    public event Action? CloseRequested;
    public event Action<PopupViewModel>? OpenRequested;
    /// <summary>The link was read, or could not be read (<see cref="FailureHost.Failure"/>).</summary>
    public event Action<PopupViewModel>? LinkRead;

    [ObservableProperty] public partial PopupState State { get; set; }
    [ObservableProperty] public partial DownloadJob? Job { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial double Percent { get; set; }
    [ObservableProperty] public partial string? PercentText { get; set; }
    [ObservableProperty] public partial string? StageText { get; set; }
    [ObservableProperty] public partial bool HasFigure { get; set; }
    [ObservableProperty] public partial string? BytesText { get; set; }
    [ObservableProperty] public partial string? SpeedText { get; set; }
    [ObservableProperty] public partial string? EtaText { get; set; }
    [ObservableProperty] public partial string? SavedName { get; set; }
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(VideoCommand))] public partial bool HasVideo { get; set; } = true;
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(AudioCommand))] public partial bool HasAudio { get; set; } = true;

    /// <summary>An Instagram photo, or a set of photos and videos: each has keys of its own.</summary>
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsVideo))] public partial bool IsPhoto { get; set; }
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsVideo))] public partial bool IsSet { get; set; }
    public bool IsVideo => !IsPhoto && !IsSet;
    [ObservableProperty] public partial string? SetCount { get; set; }
    [ObservableProperty] public partial string? OpenText { get; set; }

    // YouTube: the picture beside the two keys, and after a download the ones that were not pressed
    [ObservableProperty] public partial bool MoreVideo { get; set; }
    [ObservableProperty] public partial bool MoreAudio { get; set; }
    [ObservableProperty] public partial bool MorePicture { get; set; }
    [ObservableProperty] public partial bool HasLow { get; set; }
    /// <summary>There is something to show: the link was read, or its download runs.</summary>
    public bool HasStage => State != PopupState.Reading && (_info is not null || Job is not null);
    /// <summary>Quality, length and size, for the one who rests the mouse on the picture.</summary>
    public string? FactsText => Facts.Count == 0 ? null : string.Join('\n', Facts);

    private void UpdateMore()
    {
        (MoreVideo, MoreAudio, MorePicture) = State == PopupState.Reading ? default : ScreenViewModel.More(_info ?? _picture, Url, State is PopupState.Found or PopupState.Failed, Job?.Request.Kind);
        HasLow = State is PopupState.Done or PopupState.Failed && (MoreVideo || MoreAudio || MorePicture);
        OnPropertyChanged(nameof(HasStage));
    }

    public MediaInfo? Info => _info;

    /// <summary>The bar moves only while the link is read (a hidden moving bar would still cost CPU).</summary>
    public bool IsReading => State == PopupState.Reading;
    public bool IsWorking => State == PopupState.Working;
    partial void OnStateChanged(PopupState value) { OnPropertyChanged(nameof(IsReading)); OnPropertyChanged(nameof(IsWorking)); UpdateMore(); foreach (var c in new IRelayCommand[] { VideoCommand, AudioCommand, PictureCommand }) c.NotifyCanExecuteChanged(); }

    private static string[] Parts(params string?[] parts) => parts.Where(p => !string.IsNullOrEmpty(p)).Select(p => p!).ToArray();

    /// <summary>Reads the link; stops when the popup goes away.</summary>
    public async Task ReadAsync(string? browser = null)
    {
        Failure = null;
        _picture = null;
        Title = Loc.T("ui.reading");
        State = PopupState.Reading;
        try
        {
            _info = await LinkReader.ReadAsync(Url, _gone.Token, browser);
            var m = ScreenViewModel.Facts(_info, Url);
            Title = m.Title;
            Shape = m.Shape;
            ThumbnailUrl = m.ThumbnailUrl;
            Facts = Parts(m.VideoTag, m.DurationText, m.SizeText);
            HasVideo = m.HasVideo; HasAudio = m.HasAudio;
            IsPhoto = _info.IsPhoto;
            IsSet = _info.Items.Count > 0;
            if (IsPhoto) Facts = Parts(m.DimensionsText, m.SizeText);
            if (IsSet)
            {
                Shape = ScreenViewModel.ShapeOf(_info.Items[0]);
                Facts = Parts(ScreenViewModel.CountOf(_info));
                SetCount = _info.Items.Count.ToString(Loc.Culture);
            }
            Note = m.HasVideo && m.HasAudio ? m.CompatNote : m.Note;
            State = PopupState.Found;
        }
        catch (OperationCanceledException) { return; }
        catch (AnalyzeException e) { Fail(new Failure(FailStage.Read, e.Code, e.Message)); }
        LinkRead?.Invoke(this);
        if (_info is null && Failure is { } f && await ScreenViewModel.PictureOnlyAsync(Url, f) is { } picture && State == PopupState.Failed && Failure == f && !_gone.IsCancellationRequested)
        {
            _picture = picture;
            UpdateMore();
        }
    }

    private void Fail(Failure f)
    {
        if (_info is null && Job is null) Title = Url;
        Failure = f;
        State = PopupState.Failed;
    }

    protected override string? FailedUrl => Url;
    protected override string? PartOfSet => Job is { } j ? ScreenViewModel.Partly(j) : null;

    /// <summary>Retry: the download again as it was asked for, or only the reading of the link.</summary>
    protected override Task AgainAsync(string? browser)
    {
        if (State != PopupState.Failed) return Task.CompletedTask;
        if (Job is not { IsFinished: true } old) return ReadAsync(browser);
        Failure = null;
        Job = ScreenViewModel.Requeue(old, browser);
        return Task.CompletedTask;
    }

    partial void OnJobChanged(DownloadJob? oldValue, DownloadJob? newValue)
    {
        if (oldValue is not null) oldValue.PropertyChanged -= OnJobProperty;
        if (newValue is not null) { newValue.PropertyChanged += OnJobProperty; ThumbnailUrl ??= newValue.ThumbnailUrl; } // the picture of a video that could not be read
        Describe();
    }

    private void OnJobProperty(object? sender, PropertyChangedEventArgs e) =>
        Application.Current.Dispatcher.BeginInvoke(Describe); // progress arrives on the engine's thread

    /// <summary>The popup is gone: the link is not read any further; a running download goes on.</summary>
    public void Detach()
    {
        Loc.Changed -= Reword;
        _gone.Cancel();
        if (Job is { } j) j.PropertyChanged -= OnJobProperty;
    }

    private void Describe()
    {
        if (Job is not { } j) return;
        IsPhoto = j.Request.Kind is DownloadKind.Photo or DownloadKind.Thumbnail;
        IsSet = j.Request.Kind == DownloadKind.Set;
        UpdateMore();
        OpenText = Loc.T(IsPhoto ? "ui.openphoto" : "ui.open");
        var p = ScreenViewModel.Progress(j);
        Percent = p.Percent;
        PercentText = p.PercentText;
        StageText = p.StageText;
        HasFigure = p.HasFigure; BytesText = p.BytesText; SpeedText = p.SpeedText; EtaText = p.EtaText;
        switch (j.Status)
        {
            case JobStatus.Completed or JobStatus.Skipped:
                SavedName = j.OutputPath is { } f ? Path.GetFileName(f) : j.Title;
                Note = j.NotCleaned ? Loc.T("pop.unclean") : null;
                State = PopupState.Done;
                break;
            case JobStatus.Failed when _info is not null && j.Request.Kind == DownloadKind.Thumbnail: // the video and the sound do not depend on it
                BackToKeys(new Failure(j.FailedAt, j.Error, j.ErrorText));
                break;
            case JobStatus.Failed:
                if (State != PopupState.Failed) Fail(new Failure(j.FailedAt, j.Error, j.ErrorText));
                break;
            case JobStatus.Cancelled when _info is not null: // the two buttons come back
                BackToKeys(null);
                break;
            case JobStatus.Cancelled:
                if (State != PopupState.Failed) Fail(new Failure(FailStage.Start, ErrorCode.Cancelled));
                break;
            default:
                State = PopupState.Working;
                break;
        }
    }

    /// <summary>The keys come back, with one line about why (null: the user cancelled).</summary>
    private void BackToKeys(Failure? why)
    {
        Note = why is null ? Loc.T("ui.cancelled") : TextOf(why);
        IsPhoto = _info!.IsPhoto;
        State = PopupState.Found;
        Job = null;
        UpdateMore();
    }

    private bool CanVideo => HasVideo && !IsWorking;
    private bool CanAudio => HasAudio && !IsWorking;
    private bool CanPicture => !IsWorking;

    [RelayCommand(CanExecute = nameof(CanVideo))] private void Video() => Start(audio: false);
    [RelayCommand(CanExecute = nameof(CanAudio))] private void Audio() => Start(audio: true);
    [RelayCommand(CanExecute = nameof(CanPicture))] private void Picture() => Start(audio: false, picture: true);
    /// <summary>The photo, or the whole set.</summary>
    [RelayCommand] private void Photos() => Start(audio: false);

    private void Start(bool audio, bool picture = false)
    {
        if ((_info ?? (picture ? _picture : null)) is not { } info || State is PopupState.Reading or PopupState.Working) return;
        Note = null;
        try { Job = ScreenViewModel.Enqueue(info, Url, audio, picture); } // in the background; the window stays closed
        catch (ArgumentException e) { Fail(new Failure(FailStage.Start, ErrorCode.Unknown, e.Message)); }
    }

    [RelayCommand] private void Cancel() { if (Job is { } j) Services.Queue.Cancel(j); }

    [RelayCommand]
    private void OpenFile()
    {
        if (Job?.OutputPath is { } f && File.Exists(f)) Ui.Open(f); else Ui.ShowInFolder(Job?.OutputPath ?? Services.S.DownloadFolder);
        CloseRequested?.Invoke();
    }

    [RelayCommand]
    private void OpenFolder()
    {
        Ui.ShowInFolder(Job?.OutputPath ?? Job?.Request.OutputDirectory ?? Services.S.DownloadFolder);
        CloseRequested?.Invoke();
    }

    /// <summary>The picture or the title: opens the app, with this video on its screen when it is free.</summary>
    [RelayCommand] private void Open() => OpenRequested?.Invoke(this);

    [RelayCommand] private void Close() => CloseRequested?.Invoke();
}
