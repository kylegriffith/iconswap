using System.Windows.Media;
using IconSwap.Core.Tests.Helpers;

namespace IconSwap.Core.Tests;

public sealed class AppIconServiceTests : IDisposable
{
    private static readonly IconLocation _original = new(@"C:\original.ico", 1);

    private readonly TempFolder _temp = new();
    private readonly ShortcutEditor _editor = new();
    private readonly ConfigStore _config;
    private readonly FakeElevatedRunner _elevated;
    private readonly AppIconService _service;
    private readonly ShortcutFolder[] _folders;
    private readonly string _taskbar;
    private readonly string _startMenu;
    private readonly string _desktop;
    private readonly string _webApp;
    private readonly string _image;

    public AppIconServiceTests()
    {
        // The same setup as Brave: a taskbar pin, two all-users shortcuts, and a web app.
        _folders =
        [
            new(Directory.CreateDirectory(_temp.File("own")).FullName, "Taskbar", false, NeedsAdmin: false),
            new(Directory.CreateDirectory(_temp.File("shared")).FullName, "Start Menu (all users)", false, NeedsAdmin: true),
        ];
        _taskbar = TestShortcut.Create(_temp.File(@"own\Brave.lnk"), _original, "--source-shortcut-location=desktop");
        _webApp = TestShortcut.Create(_temp.File(@"own\Web app.lnk"), _original, "--app-id=abc");
        _startMenu = TestShortcut.Create(_temp.File(@"shared\Brave.lnk"), _original, "--source-shortcut-location=start-menu");
        _desktop = TestShortcut.Create(_temp.File(@"shared\Brave desktop.lnk"), _original, "--source-shortcut-location=desktop");
        TestShortcut.Create(_temp.File(@"shared\Shared web app.lnk"), _original, "--app-id=abc");
        _image = _temp.File("logo.png");
        File.WriteAllBytes(_image, TestImage.Png(64, 64, Colors.Red));

        var log = new FakeLog();
        var icons = new IconStore(_temp.File("icons"));
        _config = new ConfigStore(_temp.File("config.json"));
        var shortcuts = new IconService(_editor, new FakeNotifier(), icons, _config, log);
        _elevated = new FakeElevatedRunner(
            new ElevatedChanges(_folders, new ShortcutScanner(_editor, log), shortcuts, _config, log), _config);
        _service = new AppIconService(shortcuts, _editor, new FakeNotifier(), icons, _config, _elevated);
    }

    public void Dispose() => _temp.Dispose();

    [Fact]
    public async Task ApplyChangesOwnShortcutsAndReportsTheRest()
    {
        var result = _service.Apply(Brave(), _image);

        Assert.Equal([_taskbar], result.Changed);
        Assert.Equal([_desktop, _startMenu], result.NeedsAdmin.Order());
        Assert.Empty(result.Failed);
        Assert.Empty(_elevated.Calls);
        Assert.StartsWith(_temp.File("icons"), IconOf(_taskbar).Path);
        Assert.Equal(_original, IconOf(_startMenu));
        Assert.Equal(_original, IconOf(_webApp));
        Assert.Equal(IconOf(_taskbar).Path, Assert.Single(_config.Load().Rules).IconPath);

        await _service.RestoreAsync(Brave());

        Assert.Equal(_original, IconOf(_taskbar));
        Assert.Empty(_elevated.Calls); // nothing shared was changed, so no admin prompt
        Assert.Empty(_config.Load().Rules);
        Assert.Empty(_config.Load().OriginalIcons);
    }

    [Fact]
    public async Task AdminApplyAndRestoreChangeOnlyThisAppsSharedShortcuts()
    {
        var result = await _service.ApplyWithAdminAsync(Brave(), _image);

        // Includes the user's own shortcut, because the rule is for the whole app.
        Assert.Equal(3, result.Changed.Count);
        Assert.StartsWith(_temp.File("icons"), IconOf(_startMenu).Path);
        Assert.Equal(IconOf(_startMenu), IconOf(_taskbar));
        Assert.False(Assert.Single(_config.Load().Rules).IsPaused);
        Assert.Equal(_original, IconOf(_temp.File(@"shared\Shared web app.lnk")));

        _service.Apply(Brave(), _image);
        Assert.Single(_config.Load().Rules); // the same app keeps one rule
        result = await _service.RestoreAsync(Brave());

        Assert.Equal(3, result.Changed.Count);
        Assert.All([_taskbar, _startMenu, _desktop], path => Assert.Equal(_original, IconOf(path)));
        Assert.Equal([ElevatedChanges.ApplyMode, ElevatedChanges.RestoreMode], _elevated.Calls);
        Assert.Empty(_config.Load().Rules);
        Assert.Empty(_config.Load().OriginalIcons);
    }

    [Fact]
    public async Task DecliningTheAdminPromptChangesNothing()
    {
        _elevated.Accept = false;

        var result = await _service.ApplyWithAdminAsync(Brave(), _image);

        Assert.True(result.AdminDeclined);
        Assert.Empty(result.Changed);
        Assert.True(_elevated.WasPausedDuringPrompt);
        Assert.Equal(_original, IconOf(_taskbar));
        Assert.Equal(_original, IconOf(_startMenu));
        Assert.Empty(_config.Load().Rules);
        Assert.Empty(_config.Load().OriginalIcons);
    }

    [Fact]
    public async Task DecliningAdminRestoreKeepsTheBackups()
    {
        await _service.ApplyWithAdminAsync(Brave(), _image);
        _service.Apply(Brave(), _image);
        _elevated.Accept = false;

        var result = await _service.RestoreAsync(Brave());

        Assert.Equal([_taskbar], result.Changed);
        Assert.True(result.AdminDeclined);
        Assert.Equal(2, _config.Load().OriginalIcons.Count);
        // Paused, so the background process doesn't undo the part that was restored.
        Assert.True(Assert.Single(_config.Load().Rules).IsPaused);
    }

    [Fact]
    public async Task ElevatedCopyThatDoesNothingIsReportedAsFailure()
    {
        _elevated.DoNothing = true;

        var result = await _service.ApplyWithAdminAsync(Brave(), _image);

        Assert.Equal([_desktop, _startMenu], result.Failed.Order());
        Assert.False(result.AdminDeclined);
        Assert.Empty(_config.Load().OriginalIcons);
    }

    [Fact]
    public async Task SharedShortcutWithoutABackupIsLeftAlone()
    {
        var app = Brave();
        // Appears after the scan, so the app never saw it and has no backup for it.
        var added = TestShortcut.Create(_temp.File(@"shared\New.lnk"), _original, "");

        await _service.ApplyWithAdminAsync(app, _image);

        Assert.Equal(_original, IconOf(added));
        Assert.NotEqual(_original, IconOf(_startMenu));
    }

    private IReadOnlyList<ScannedShortcut> Brave()
    {
        var all = new ShortcutScanner(_editor, new FakeLog()).Scan(_folders);
        var brave = AppIdentity.For(_editor.Read(_taskbar));
        return [.. all.Where(found => AppIdentity.For(found.Shortcut) == brave)];
    }

    private IconLocation IconOf(string path) => _editor.Read(path).Icon;

    /// <summary>Does the elevated work directly, without the admin prompt.</summary>
    private sealed class FakeElevatedRunner(ElevatedChanges changes, ConfigStore config) : IElevatedRunner
    {
        public bool Accept { get; set; } = true;

        public bool DoNothing { get; set; }

        public bool WasPausedDuringPrompt { get; private set; }

        public List<string> Calls { get; } = [];

        public Task<bool> RunAsync(string mode, string ruleId)
        {
            Calls.Add(mode);
            WasPausedDuringPrompt = config.Load().Rules.All(rule => rule.IsPaused);
            if (Accept && !DoNothing)
            {
                Assert.True(changes.Run(mode, ruleId));
                Assert.False(changes.Run(mode, "unknown rule"));
            }

            return Task.FromResult(Accept);
        }
    }
}
