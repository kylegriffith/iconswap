using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IconSwap.App.Services;
using IconSwap.Core;
using Wpf.Ui.Controls;

namespace IconSwap.App.ViewModels;

/// <summary>The main window: the shortcut list, the icon picker and the buttons.</summary>
/// <remarks>
/// MVVM: this class holds the state and actions and knows nothing about controls. The XAML binds to
/// it. Slow work goes through Task.Run, which uses another thread so the window stays responsive.
/// </remarks>
public sealed partial class MainViewModel : ObservableObject
{
    private const int ListImageSize = 32;
    private const int ThumbnailSize = 48;

    private readonly IReadOnlyList<ShortcutFolder> _folders;
    private readonly ShortcutScanner _scanner;
    private readonly IShortcutImageReader _images;
    private readonly IconService _icons;
    private readonly IExplorerRestarter _explorer;
    private readonly IDialogs _dialogs;
    private readonly List<IconFile> _browsedIcons = [];

    // Counts reloads, so an older one that is still running knows to stop.
    private int _iconLoad;

    public MainViewModel(
        IReadOnlyList<ShortcutFolder> folders,
        ShortcutScanner scanner,
        IShortcutImageReader images,
        IconService icons,
        IExplorerRestarter explorer,
        IDialogs dialogs,
        SettingsViewModel settings)
    {
        _folders = folders;
        _scanner = scanner;
        _images = images;
        _icons = icons;
        _explorer = explorer;
        _dialogs = dialogs;
        Settings = settings;
        Shortcuts = CreateShortcutView([]);
        Icons = CreateIconView([]);

        settings.IconFoldersChanged += async (_, _) => await RunAsync(LoadIconsAsync);
    }

    public SettingsViewModel Settings { get; }

    /// <summary>A "collection view" adds filtering and grouping on top of a list.</summary>
    [ObservableProperty]
    public partial ICollectionView Shortcuts { get; private set; }

    [ObservableProperty]
    public partial ICollectionView Icons { get; private set; }

    [ObservableProperty]
    public partial string ShortcutSearch { get; set; } = "";

    [ObservableProperty]
    public partial string IconSearch { get; set; } = "";

    // The "Notify..." attributes also refresh things that depend on this property.
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ApplyCommand), nameof(RestoreCommand))]
    public partial ShortcutViewModel? SelectedShortcut { get; set; }

    [ObservableProperty]
    public partial IconViewModel? SelectedIcon { get; set; }

    /// <summary>The selected icon at 16, 32 and 256 pixels, or null while there is nothing to show.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ApplyCommand))]
    public partial IReadOnlyList<BitmapSource>? Preview { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(
        nameof(RefreshCommand), nameof(ApplyCommand), nameof(RestoreCommand),
        nameof(BrowseCommand), nameof(RestartExplorerCommand))]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    public partial bool HasNoIcons { get; private set; }

    [ObservableProperty]
    public partial bool IsSettingsOpen { get; set; }

    [ObservableProperty]
    public partial string Message { get; private set; } = "";

    [ObservableProperty]
    public partial bool IsMessageOpen { get; set; }

    [ObservableProperty]
    public partial InfoBarSeverity MessageSeverity { get; private set; }

    private bool IsIdle => !IsBusy;

    private bool CanApply => IsIdle && SelectedShortcut is { NeedsAdmin: false } && Preview is not null;

    private bool CanRestore => IsIdle && SelectedShortcut is { NeedsAdmin: false, IsChanged: true };

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task RefreshAsync() => RunAsync(async () =>
    {
        await LoadShortcutsAsync();
        await LoadIconsAsync();
    });

    [RelayCommand(CanExecute = nameof(CanApply))]
    private Task ApplyAsync() => RunAsync(async () =>
    {
        var shortcut = SelectedShortcut!;
        var icon = SelectedIcon!;
        await Task.Run(() => _icons.SetIcon(shortcut.ShortcutPath, icon.Path));
        shortcut.IsChanged = true;
        await UpdateImageAsync(shortcut);
        Show(InfoBarSeverity.Success, ChangedMessage(shortcut, $"{shortcut.Name} now uses “{icon.Name}”."));
    });

    [RelayCommand(CanExecute = nameof(CanRestore))]
    private Task RestoreAsync() => RunAsync(async () =>
    {
        var shortcut = SelectedShortcut!;
        await Task.Run(() => _icons.Restore(shortcut.ShortcutPath));
        shortcut.IsChanged = false;
        await UpdateImageAsync(shortcut);
        Show(InfoBarSeverity.Success, ChangedMessage(shortcut, $"{shortcut.Name} has its original icon back."));
    });

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private Task BrowseAsync() => RunAsync(async () =>
    {
        if (_dialogs.PickImage() is not { } path)
        {
            return;
        }

        _browsedIcons.RemoveAll(icon => icon.Path.Equals(path, StringComparison.OrdinalIgnoreCase));
        _browsedIcons.Insert(0, new IconFile(path));
        IconSearch = "";
        await LoadIconsAsync();
        SelectedIcon = FindIcon(path);
    });

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task RestartExplorerAsync()
    {
        var confirmed = await _dialogs.ConfirmAsync(
            "Restart Explorer?",
            "The taskbar disappears for a moment and open folder windows close. Your other apps keep running.",
            "Restart");
        if (confirmed)
        {
            await RunAsync(_explorer.RestartAsync);
        }
    }

    [RelayCommand]
    private void ToggleSettings() => IsSettingsOpen = !IsSettingsOpen;

    // The toolkit calls these "On...Changed" methods after the property changes.
    partial void OnShortcutSearchChanged(string value) => Shortcuts.Refresh();

    partial void OnIconSearchChanged(string value) => Icons.Refresh();

    partial void OnSelectedShortcutChanged(ShortcutViewModel? value) => IsMessageOpen = false;

    // "async void" is only for event-like methods such as this one, where nobody can await the result.
    async partial void OnSelectedIconChanged(IconViewModel? value)
    {
        Preview = null;
        if (value is null)
        {
            return;
        }

        try
        {
            var preview = await Task.Run(() => IconPreview.Load(value.Path, 16, 32, 256));

            // The user may have clicked another icon while this one was loading.
            if (SelectedIcon == value)
            {
                Preview = preview;
            }
        }
        catch (Exception e) when (ExpectedErrors.Includes(e))
        {
            Show(InfoBarSeverity.Error, $"Can't use {value.Name}: {e.Message}");
        }
    }

    private async Task LoadShortcutsAsync()
    {
        var selected = SelectedShortcut?.ShortcutPath;
        var items = await Task.Run(() =>
        {
            var changed = _icons.GetChangedShortcuts();
            return _scanner.Scan(_folders)
                .Select(found => new ShortcutViewModel(found, AppGroup.For(found.Shortcut))
                {
                    IsChanged = changed.Contains(found.Shortcut.ShortcutPath),
                })
                .OrderBy(item => item.Group.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(item => item.Group.TargetPath, StringComparer.Ordinal)
                .ThenBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        });

        Shortcuts = CreateShortcutView(items);
        SelectedShortcut = items.Find(item => item.ShortcutPath == selected && MatchesSearch(item));

        // Show the list first, then fill in the pictures. WPF moves property changes to the UI thread.
        await Task.Run(() =>
        {
            foreach (var item in items)
            {
                item.Image = _images.Read(item.ShortcutPath, ListImageSize);
            }
        });
    }

    private async Task LoadIconsAsync()
    {
        var load = ++_iconLoad;
        var selected = SelectedIcon?.Path;
        string[] folders = [.. Settings.IconFolders, IconLibrary.BundledFolder];
        var items = await Task.Run(() => _browsedIcons
            .Concat(IconLibrary.Find(folders))
            .DistinctBy(icon => icon.Path, StringComparer.OrdinalIgnoreCase)
            .Select(icon => new IconViewModel(icon))
            .ToList());

        if (load != _iconLoad)
        {
            return;
        }

        Icons = CreateIconView(items);
        HasNoIcons = items.Count == 0;
        SelectedIcon = selected is null ? null : FindIcon(selected);

        // Not awaited: large folders take a while, and the picker is usable in the meantime.
        _ = Task.Run(() => LoadThumbnails(items, load));
    }

    private void LoadThumbnails(IReadOnlyList<IconViewModel> items, int load)
    {
        foreach (var item in items)
        {
            if (load != Volatile.Read(ref _iconLoad))
            {
                return;
            }

            try
            {
                item.Thumbnail = IconPreview.Load(item.Path, ThumbnailSize)[0];
            }
            catch (Exception e) when (ExpectedErrors.Includes(e))
            {
                // Leave the picture empty; selecting the icon explains what is wrong with it.
            }
        }
    }

    private async Task UpdateImageAsync(ShortcutViewModel shortcut) =>
        shortcut.Image = await Task.Run(() => _images.Read(shortcut.ShortcutPath, ListImageSize));

    /// <summary>Runs an action with the progress indicator on, and shows expected errors as a message.</summary>
    private async Task RunAsync(Func<Task> action)
    {
        IsBusy = true;
        IsMessageOpen = false;
        try
        {
            await action();
        }
        catch (Exception e) when (ExpectedErrors.Includes(e))
        {
            Show(InfoBarSeverity.Error, e.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Show(InfoBarSeverity severity, string message)
    {
        MessageSeverity = severity;
        Message = message;
        IsMessageOpen = true;
    }

    private static string ChangedMessage(ShortcutViewModel shortcut, string message) =>
        shortcut.Location == ShortcutFolder.TaskbarLabel
            ? $"{message} If the taskbar still shows the old one, click Restart Explorer."
            : message;

    private IconViewModel? FindIcon(string path) =>
        Icons.Cast<IconViewModel>().FirstOrDefault(icon => icon.Path.Equals(path, StringComparison.OrdinalIgnoreCase));

    private bool MatchesSearch(ShortcutViewModel shortcut) => shortcut.Contains(ShortcutSearch.Trim());

    private ListCollectionView CreateShortcutView(List<ShortcutViewModel> items)
    {
        var view = new ListCollectionView(items) { Filter = item => MatchesSearch((ShortcutViewModel)item) };
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ShortcutViewModel.Group)));
        return view;
    }

    private ListCollectionView CreateIconView(List<IconViewModel> items) => new(items)
    {
        Filter = item => ((IconViewModel)item).Name.Contains(IconSearch.Trim(), StringComparison.CurrentCultureIgnoreCase),
    };
}
