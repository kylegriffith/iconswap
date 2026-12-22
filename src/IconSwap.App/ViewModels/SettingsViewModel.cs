using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IconSwap.App.Services;
using IconSwap.Core;

namespace IconSwap.App.ViewModels;

/// <summary>The settings page. Every change is saved immediately.</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ConfigStore _configStore;
    private readonly AppPaths _paths;
    private readonly IDialogs _dialogs;
    private readonly ThemeService _themes;
    private readonly KeepIconsService _keepIcons;
    private readonly IAppUpdater _updater;

    public SettingsViewModel(
        ConfigStore configStore, AppPaths paths, IDialogs dialogs, ThemeService themes, KeepIconsService keepIcons,
        IAppUpdater updater)
    {
        _configStore = configStore;
        _paths = paths;
        _dialogs = dialogs;
        _themes = themes;
        _keepIcons = keepIcons;
        _updater = updater;
        UpdateStatus = updater.IsInstalled ? "" : "Updates only work in the installed version.";

        var config = configStore.Load();
        IconFolders = new ObservableCollection<string>(config.CustomIconFolders);
        _theme = config.Theme;
        _keepIconsApplied = config.KeepIconsApplied;
        _glassDarkness = config.GlassDarkness ?? themes.GlassDarkness;
        themes.GlassDarkness = _glassDarkness;
    }

    /// <summary>Raised after a folder was added or removed, so the icon picker can reload.</summary>
    public event EventHandler? IconFoldersChanged;

    // An ObservableCollection tells the window when items are added or removed.
    public ObservableCollection<string> IconFolders { get; }

    public IReadOnlyList<AppTheme> Themes { get; } = Enum.GetValues<AppTheme>();

    private AppTheme _theme;

    public AppTheme Theme
    {
        get => _theme;
        set
        {
            if (SetProperty(ref _theme, value))
            {
                _configStore.Update(config => config with { Theme = value });
                _themes.Apply(value);
            }
        }
    }

    private bool _keepIconsApplied;

    public bool KeepIconsApplied
    {
        get => _keepIconsApplied;
        set
        {
            if (SetProperty(ref _keepIconsApplied, value))
            {
                _configStore.Update(config => config with { KeepIconsApplied = value });
                _keepIcons.Update();
            }
        }
    }

    private double _glassDarkness;

    /// <summary>From 0 (clear) to 0.6. The slider moves in steps, so this saves only a few times.</summary>
    public double GlassDarkness
    {
        get => _glassDarkness;
        set
        {
            if (SetProperty(ref _glassDarkness, value))
            {
                _themes.GlassDarkness = value;
                _configStore.Update(config => config with { GlassDarkness = value });
            }
        }
    }

    // [RelayCommand] generates "AddFolderCommand", which a button in XAML can bind to.
    [RelayCommand]
    private void AddFolder()
    {
        if (_dialogs.PickFolder() is { } folder && !IconFolders.Contains(folder, StringComparer.OrdinalIgnoreCase))
        {
            IconFolders.Add(folder);
            SaveFolders();
        }
    }

    [RelayCommand]
    private void RemoveFolder(string folder)
    {
        IconFolders.Remove(folder);
        SaveFolders();
    }

    public string Version => _updater.CurrentVersion;

    [ObservableProperty]
    public partial string UpdateStatus { get; private set; }

    /// <summary>True once an update is downloaded and can be installed.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CheckForUpdatesCommand))]
    public partial bool IsUpdateReady { get; private set; }

    private bool CanCheckForUpdates => _updater.IsInstalled && !IsUpdateReady;

    // The generated command disables its button while this method is still running.
    [RelayCommand(CanExecute = nameof(CanCheckForUpdates))]
    private async Task CheckForUpdatesAsync()
    {
        try
        {
            UpdateStatus = "Checking…";
            if (await _updater.CheckAsync() is not { } version)
            {
                UpdateStatus = "You have the newest version.";
                return;
            }

            await _updater.DownloadAsync(percent => UpdateStatus = $"Downloading version {version}: {percent}%");
            UpdateStatus = $"Version {version} is ready to install.";
            IsUpdateReady = true;
        }
        catch (UpdateFailedException e)
        {
            UpdateStatus = $"Could not get the update: {e.Message}";
        }
    }

    [RelayCommand]
    private void InstallUpdate()
    {
        try
        {
            _updater.InstallAndRestart();
        }
        catch (UpdateFailedException e)
        {
            UpdateStatus = $"Could not install the update: {e.Message}";
        }
    }

    [RelayCommand]
    private void OpenLogFolder() => _dialogs.OpenFolder(_paths.LogsFolder);

    private void SaveFolders()
    {
        _configStore.Update(config => config with { CustomIconFolders = [.. IconFolders] });
        IconFoldersChanged?.Invoke(this, EventArgs.Empty);
    }
}
