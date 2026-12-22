namespace IconSwap.Core;

/// <summary>
/// The work of the background process: applies all rules once, then again whenever a shortcut or
/// the config changes.
/// </summary>
public sealed class IconKeeper : IDisposable
{
    /// <summary>
    /// Updaters change several files in a row. Waiting until it has been quiet for this long
    /// handles them all at once. This is called "debouncing".
    /// </summary>
    public static readonly TimeSpan DefaultQuietTime = TimeSpan.FromSeconds(2);

    private const int MaxRetries = 3;

    private readonly IReadOnlyList<ShortcutFolder> _folders;
    private readonly AppPaths _paths;
    private readonly RuleApplier _applier;
    private readonly ConfigStore _configStore;
    private readonly IAppLog _log;
    private readonly TimeSpan _quietTime;
    private readonly List<FileSystemWatcher> _watchers = [];
    private readonly Timer _timer;
    private readonly Lock _lock = new();
    private int _retries;
    private bool _isStopped;

    public IconKeeper(
        IReadOnlyList<ShortcutFolder> folders,
        AppPaths paths,
        RuleApplier applier,
        ConfigStore configStore,
        IAppLog log,
        TimeSpan quietTime)
    {
        _folders = folders;
        _paths = paths;
        _applier = applier;
        _configStore = configStore;
        _log = log;
        _quietTime = quietTime;
        _timer = new Timer(_ => Check());
    }

    /// <summary>
    /// Raised once when there is nothing left to do: the user turned the feature off or restored
    /// every icon. Raised on a background thread.
    /// </summary>
    public event EventHandler? Finished;

    public void Start()
    {
        // Watch first and check second, so a change in between isn't missed.
        foreach (var folder in _folders.Where(folder => !folder.NeedsAdmin && Directory.Exists(folder.Path)))
        {
            Watch(folder.Path, "*.lnk", folder.Recursive);
        }

        Directory.CreateDirectory(_paths.Root);
        Watch(_paths.Root, Path.GetFileName(_paths.ConfigFile), recursive: false);
        _timer.Change(TimeSpan.Zero, Timeout.InfiniteTimeSpan);
    }

    public void Dispose()
    {
        // Waits for a check that is still running.
        lock (_lock)
        {
            _isStopped = true;
            _watchers.ForEach(watcher => watcher.Dispose());
            _timer.Dispose();
        }
    }

    private void Watch(string folder, string filter, bool recursive)
    {
        var watcher = new FileSystemWatcher(folder, filter) { IncludeSubdirectories = recursive };
        watcher.Created += (_, _) => CheckSoon();
        watcher.Changed += (_, _) => CheckSoon();
        watcher.Renamed += (_, _) => CheckSoon();
        // Raised when so much happens at once that Windows drops events. Checking everything catches up.
        watcher.Error += (_, _) => CheckSoon();
        watcher.EnableRaisingEvents = true;
        _watchers.Add(watcher);
    }

    private void CheckSoon()
    {
        _retries = 0;
        Schedule();
    }

    // Setting the timer again restarts the wait.
    private void Schedule()
    {
        try
        {
            _timer.Change(_quietTime, Timeout.InfiniteTimeSpan);
        }
        catch (ObjectDisposedException)
        {
            // An event arrived while we were stopping.
        }
    }

    private void Check()
    {
        var isFinished = false;
        lock (_lock)
        {
            if (_isStopped)
            {
                return;
            }

            try
            {
                if (!_configStore.Load().NeedsBackground)
                {
                    _isStopped = true;
                    isFinished = true;
                }
                else if (!_applier.ApplyAll() && _retries++ < MaxRetries)
                {
                    Schedule(); // the updater may still have the file open
                }
            }
            catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                _log.Write($"Background check failed: {e.Message}");
            }
        }

        if (isFinished)
        {
            Finished?.Invoke(this, EventArgs.Empty);
        }
    }
}
