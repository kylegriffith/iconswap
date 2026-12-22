using System.Windows;
using System.Windows.Threading;
using IconSwap.App.Services;
using IconSwap.App.ViewModels;
using IconSwap.App.Views;
using IconSwap.Core;
using Microsoft.Extensions.DependencyInjection;

namespace IconSwap.App;

/// <summary>
/// Application entry point. "partial" means the rest of this class is generated from App.xaml.
/// </summary>
public partial class App : Application
{
    private readonly ServiceProvider _services;

    public App()
        : this(AppPaths.ForCurrentUser(), ShortcutFolder.GetAll())
    {
    }

    /// <summary>Lets a test run the app on other folders than the user's real ones.</summary>
    public App(AppPaths paths, IReadOnlyList<ShortcutFolder> folders)
    {
        // Dependency injection: we list the parts once, and the container creates each one and
        // passes it to the constructors that ask for it.
        _services = new ServiceCollection()
            .AddSingleton(paths)
            .AddSingleton(folders)
            .AddSingleton<IAppLog>(new FileLog(paths.LogsFolder, TimeProvider.System))
            .AddSingleton(new ConfigStore(paths.ConfigFile))
            .AddSingleton(new IconStore(paths.IconsFolder))
            .AddSingleton<IShortcutEditor, ShortcutEditor>()
            .AddSingleton<IShortcutImageReader, ShortcutImageReader>()
            .AddSingleton<IShellNotifier, ShellNotifier>()
            .AddSingleton<IExplorerRestarter, ExplorerRestarter>()
            .AddSingleton<ShortcutScanner>()
            .AddSingleton<IconService>()
            .AddSingleton<IElevatedRunner, ElevatedRunner>()
            .AddSingleton<AppIconService>()
            .AddSingleton<ElevatedChanges>()
            .AddSingleton<IDialogs, Dialogs>()
            .AddSingleton<ThemeService>()
            .AddSingleton<SettingsViewModel>()
            .AddSingleton<MainViewModel>()
            .AddSingleton<MainWindow>()
            .BuildServiceProvider();

        DispatcherUnhandledException += OnUnhandledException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Started by ourselves as administrator: do that one job without showing a window.
        if (e.Args is [ElevatedChanges.ApplyMode or ElevatedChanges.RestoreMode, var ruleId])
        {
            Shutdown(RunElevated(e.Args[0], ruleId));
            return;
        }

        try
        {
            _services.GetRequiredService<MainWindow>().Show();
        }
        catch (InvalidDataException error)
        {
            // The config file is damaged. Stop, so we don't overwrite the original-icon backups.
            MessageBox.Show(error.Message, "IconSwap", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private int RunElevated(string mode, string ruleId)
    {
        try
        {
            return _services.GetRequiredService<ElevatedChanges>().Run(mode, ruleId) ? 0 : 1;
        }
        catch (Exception e) when (ExpectedErrors.Includes(e))
        {
            _services.GetRequiredService<IAppLog>().Write($"{mode} failed: {e.Message}");
            return 1;
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services.Dispose();
        base.OnExit(e);
    }

    /// <summary>Last resort for bugs: write the details to the log before the app closes.</summary>
    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _services.GetRequiredService<IAppLog>().Write($"Crash: {e.Exception}");
        MessageBox.Show(
            $"IconSwap has to close because of an unexpected error. The log file has the details.\n\n{e.Exception.Message}",
            "IconSwap", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
        Shutdown(1);
    }
}
