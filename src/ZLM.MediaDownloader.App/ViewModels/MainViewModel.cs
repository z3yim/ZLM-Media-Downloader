using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ZLM.MediaDownloader.App.ViewModels;

/// <summary>What every design binds to: the screen, the settings sheet and the engines' state.</summary>
public sealed partial class MainViewModel : ObservableObject
{
    public ScreenViewModel Screen { get; } = new();
    public SettingsViewModel Settings { get; } = new();
    public EngineCare Engines { get; } = new();

    [ObservableProperty] public partial bool ShowSettings { get; set; }

    /// <summary>The engines are being set up for the first time (or repaired after going missing): the screen waits.</summary>
    public bool ShowSetup => !EngineCare.Ready;

    public MainViewModel() =>
        Engines.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(EngineCare.Busy)) OnPropertyChanged(nameof(ShowSetup)); };

    [RelayCommand] private void ToggleSettings() => ShowSettings = !ShowSettings;
    [RelayCommand] private void CloseSettings() => ShowSettings = false;
}
