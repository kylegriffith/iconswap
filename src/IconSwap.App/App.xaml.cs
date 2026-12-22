using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using IconSwap.App.Services;
using IconSwap.App.ViewModels;
using IconSwap.App.Views;
using IconSwap.Core;
using Microsoft.Extensions.DependencyInjection;
using Velopack.Sources;

namespace IconSwap.App;

/// <summary>
/// Application entry point. "partial" means the rest of this class is generated from App.xaml.
/// </summary>
public partial class App : Application
{
    private const string ReapplyMode = "--reapply";

    private readonly ServiceProvider _services;
    private readonly AppPaths _paths;

    // Kept in fields because Windows releases them when nothing refers to them anymore.
    private Mutex? _backgroundMutex;
    private EventWaitHandle? _showWindowEvent;
    private TrayIcon? _trayIcon;

    public App()
        : this(AppPaths.ForCurrentUser(), ShortcutFolder.GetAll())
    {
    }

    /// <summary>
    /// Lets a test run the app on other folders than the user's real ones, and replace services
    /// that change Windows itself.
    /// </summary>
    public App(AppPaths paths, IReadOnlyList<ShortcutFolder> folders, Action<IServiceCollection>? replaceServices = null)
    {
        _paths = paths;

        // Dependency injection: we list the parts once, and the container creates each one and
        // passes it to the constructors that ask for it.
        var services = new ServiceCollection()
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
            .AddSingleton<RuleApplier>()
            .AddSingleton<IStartupRegistration>(new StartupRegistration(StartupRegistration.RunKey))
            .AddSingleton<IBackgroundProcess, BackgroundProcess>()
            .AddSingleton<KeepIconsService>()
            .AddSingleton<IDialogs, Dialogs>()
            .AddSingleton<IAppUpdater>(_ => new VelopackUpdater(new GithubSource(VelopackUpdater.RepositoryUrl, null, false)))
            .AddSingleton<ThemeService>()
            .AddSingleton<SettingsViewModel>()
            .AddSingleton<MainViewModel>()
            .AddSingleton<MainWindow>()
            // A "factory", because one constructor argument isn't a service.
            .AddSingleton(provider => ActivatorUtilities.CreateInstance<IconKeeper>(provider, IconKeeper.DefaultQuietTime));
        replaceServices?.Invoke(services);
        _services = services.BuildServiceProvider();

        DispatcherUnhandledException += OnUnhandledException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        switch (e.Args)
        {
            // Started by ourselves as administrator: do that one job without showing a window.
            case [ElevatedChanges.ApplyMode or ElevatedChanges.RestoreMode, var ruleId]:
                RunAndExit(() => _services.GetRequiredService<ElevatedChanges>().Run(e.Args[0], ruleId));
                break;
            case [ReapplyMode]:
                RunAndExit(_services.GetRequiredService<RuleApplier>().ApplyAll);
                break;
            case [BackgroundProcess.Mode]:
                StartBackground();
                break;
            default:
                ShowMainWindow();
                break;
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        _services.Dispose();
        base.OnExit(e);
    }

    private void RunAndExit(Func<bool> action)
    {
        try
        {
            Shutdown(action() ? 0 : 1);
        }
        catch (Exception e) when (ExpectedErrors.Includes(e))
        {
            _services.GetRequiredService<IAppLog>().Write($"Failed: {e.Message}");
            Shutdown(1);
        }
    }

    private void StartBackground()
    {
        // There is no window to close, so only Shutdown() ends the process.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _backgroundMutex = new Mutex(false, BackgroundProcess.MutexName(_paths), out var isFirst);
        if (!isFirst)
        {
            Shutdown();
            return;
        }

        _trayIcon = new TrayIcon(OpenWindowFromTray, Shutdown);
        var keeper = _services.GetRequiredService<IconKeeper>();
        // The event comes from another thread; the dispatcher runs this on the UI thread.
        keeper.Finished += (_, _) => Dispatcher.InvokeAsync(Shutdown);
        keeper.Start();
    }

    /// <summary>The window runs in its own process. If it is already open, that copy comes to the front.</summary>
    private static void OpenWindowFromTray()
    {
        using var process = Process.Start(Environment.ProcessPath!);
    }

    private void ShowMainWindow()
    {
        _showWindowEvent = new EventWaitHandle(
            false, EventResetMode.AutoReset, BackgroundProcess.ShowWindowEventName(_paths), out var isFirst);
        if (!isFirst)
        {
            // Another copy already has the window open. Ask it to show itself.
            _showWindowEvent.Set();
            Shutdown();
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
            return;
        }

        ThreadPool.RegisterWaitForSingleObject(
            _showWindowEvent,
            (_, _) => Dispatcher.InvokeAsync(() => (MainWindow as MainWindow)?.BringToFront()),
            null, Timeout.Infinite, executeOnlyOnce: false);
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
