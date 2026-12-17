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
/// One desktop popup: a copied link that was read in the background (Download video | Download audio → progress →
/// Open file | Open folder), or a download that ended while the window was out of sight. It acts only on its own link.
/// </summary>
public sealed partial class PopupViewModel : ObservableObject
{
    private MediaInfo? _info;

    /// <summary>A copied link, shown at once while it is read in the background (<see cref="Fill"/> or <see cref="Fail"/>).</summary>
    public PopupViewModel(string url)
    {
        Url = url;
        PlatformId = Platform.Detect(url).Id;
        Title = Loc.T("ui.reading");
        Facts = Parts(Platform.ById(PlatformId).Name);
        State = PopupState.Reading;
    }

    /// <summary>The copied link has been read: ready to download.</summary>
    public void Fill(MediaInfo info)
    {
        _info = info;
        var f = ScreenViewModel.Facts(info, Url);
        Title = f.Title;
        ThumbnailUrl = f.ThumbnailUrl;
        Facts = Parts(Platform.ById(f.PlatformId).Name, f.ResolutionText, f.FpsText, f.SizeText);
        Note = f.CompatNote;
        State = PopupState.Found;
    }

    /// <summary>The copied link could not be read.</summary>
    public void Fail(string text)
    {
        Title = Url;
        ErrorText = text;
        State = PopupState.Failed;
    }

    /// <summary>A download that finished or failed while nobody was looking.</summary>
    public PopupViewModel(DownloadJob job)
    {
        Url = job.Request.Url;
        Title = job.Title ?? Path.GetFileName(job.OutputPath) ?? job.Request.Url;
        ThumbnailUrl = job.ThumbnailUrl;
        PlatformId = Platform.Detect(job.Request.Url).Id;
        State = PopupState.Working;
        Facts = Parts(Platform.ById(PlatformId).Name);
        Job = job;
    }

    public string Url { get; }
    public string PlatformId { get; }
    [ObservableProperty] public partial string Title { get; set; }
    [ObservableProperty] public partial string? ThumbnailUrl { get; set; }
    [ObservableProperty] public partial IReadOnlyList<string> Facts { get; set; }

    public event Action? CloseRequested;
    public event Action<PopupViewModel>? OpenRequested;

    [ObservableProperty] public partial PopupState State { get; set; }
    [ObservableProperty] public partial DownloadJob? Job { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial double Percent { get; set; }
    [ObservableProperty] public partial string? PercentText { get; set; }
    [ObservableProperty] public partial string? StageText { get; set; }
    [ObservableProperty] public partial bool Indeterminate { get; set; }
    [ObservableProperty] public partial IReadOnlyList<string> Details { get; set; } = [];
    [ObservableProperty] public partial string? SavedName { get; set; }
    [ObservableProperty] public partial string? ErrorText { get; set; }

    public MediaInfo? Info => _info;

    /// <summary>The bar moves only while the link is read (a hidden moving bar would still cost CPU).</summary>
    public bool IsReading => State == PopupState.Reading;
    partial void OnStateChanged(PopupState value) => OnPropertyChanged(nameof(IsReading));

    private static string[] Parts(params string?[] parts) => parts.Where(p => !string.IsNullOrEmpty(p)).Select(p => p!).ToArray();

    partial void OnJobChanged(DownloadJob? oldValue, DownloadJob? newValue)
    {
        if (oldValue is not null) oldValue.PropertyChanged -= OnJobProperty;
        if (newValue is not null) newValue.PropertyChanged += OnJobProperty;
        Describe();
    }

    private void OnJobProperty(object? sender, PropertyChangedEventArgs e) =>
        Application.Current.Dispatcher.BeginInvoke(Describe); // progress arrives on the engine's thread

    /// <summary>Stops following the download (the popup is gone; the download itself goes on).</summary>
    public void Detach() { if (Job is { } j) j.PropertyChanged -= OnJobProperty; }

    private void Describe()
    {
        if (Job is not { } j) return;
        var p = ScreenViewModel.Progress(j);
        Percent = p.Percent;
        PercentText = p.PercentText;
        StageText = p.StageText;
        Indeterminate = p.IsProcessing || j.Status == JobStatus.Queued;
        Details = Parts(p.BytesText, p.SpeedText, p.EtaText);
        switch (j.Status)
        {
            case JobStatus.Completed or JobStatus.Skipped:
                SavedName = j.OutputPath is { } f ? Path.GetFileName(f) : j.Title;
                State = PopupState.Done;
                break;
            case JobStatus.Failed:
                ErrorText = Ui.ErrorText(j.Error, j.ErrorText);
                State = PopupState.Failed;
                break;
            case JobStatus.Cancelled when _info is not null: // the two buttons come back
                Note = Loc.T("ui.cancelled");
                State = PopupState.Found;
                Job = null;
                break;
            case JobStatus.Cancelled:
                ErrorText = Loc.T("ui.cancelled");
                State = PopupState.Failed;
                break;
            default:
                State = PopupState.Working;
                break;
        }
    }

    [RelayCommand] private void Video() => Start(audio: false);
    [RelayCommand] private void Audio() => Start(audio: true);

    private void Start(bool audio)
    {
        if (_info is null || State != PopupState.Found) return;
        Note = null;
        try { Job = ScreenViewModel.Enqueue(_info, Url, audio, null); } // in the background; the window stays closed
        catch (ArgumentException e) { ErrorText = e.Message; State = PopupState.Failed; }
    }

    [RelayCommand] private void Cancel() { if (Job is { } j) Services.Queue.Cancel(j); }

    [RelayCommand]
    private void Retry()
    {
        if (Job is not { IsFinished: true } old || State != PopupState.Failed) return; // one retry per failure: no second download
        try { Job = ScreenViewModel.Requeue(old); }
        catch (ArgumentException e) { ErrorText = e.Message; }
    }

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
