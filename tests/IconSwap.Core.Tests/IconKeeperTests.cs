using System.Windows.Media;
using IconSwap.Core.Tests.Helpers;

namespace IconSwap.Core.Tests;

public sealed class IconKeeperTests : IDisposable
{
    private static readonly IconLocation _original = new(@"C:\original.ico", 1);

    private readonly TempFolder _temp = new();
    private readonly ShortcutEditor _editor = new();
    private readonly ConfigStore _config;
    private readonly IconService _shortcuts;
    private readonly RuleApplier _applier;
    private readonly IconKeeper _keeper;
    private readonly string _taskbar;
    private readonly string _shared;
    private readonly IconLocation _icon;

    public IconKeeperTests()
    {
        ShortcutFolder[] folders =
        [
            new(Directory.CreateDirectory(_temp.File("own")).FullName, "Taskbar", Recursive: true, NeedsAdmin: false),
            new(Directory.CreateDirectory(_temp.File("shared")).FullName, "Desktop (all users)", false, NeedsAdmin: true),
        ];
        _taskbar = TestShortcut.Create(_temp.File(@"own\Brave.lnk"), _original, "");
        _shared = TestShortcut.Create(_temp.File(@"shared\Brave.lnk"), _original, "");
        var image = _temp.File("logo.png");
        File.WriteAllBytes(image, TestImage.Png(64, 64, Colors.Red));

        var paths = new AppPaths(_temp.File("data"));
        var log = new FakeLog();
        var icons = new IconStore(paths.IconsFolder);
        _icon = new IconLocation(icons.Import(image), 0);
        _config = new ConfigStore(paths.ConfigFile);
        _config.Save(new AppConfig { Rules = [new IconRule("1", AppIdentity.For(_editor.Read(_taskbar)), _icon.Path)] });
        _shortcuts = new IconService(_editor, new FakeNotifier(), icons, _config, log);
        _applier = new RuleApplier(folders, new ShortcutScanner(_editor, log), _shortcuts, _config, log);
        _keeper = new IconKeeper(folders, paths, _applier, _config, log, quietTime: TimeSpan.FromMilliseconds(100));
    }

    public void Dispose()
    {
        _keeper.Dispose();
        _temp.Dispose();
    }

    [Fact]
    public void ApplyAllChangesOnlyOwnMatchingShortcutsAndKeepsTheOriginal()
    {
        var webApp = TestShortcut.Create(_temp.File(@"own\Web app.lnk"), _original, "--app-id=abc");

        Assert.True(_applier.ApplyAll());

        Assert.Equal(_icon, IconOf(_taskbar));
        Assert.Equal(_original, IconOf(_shared));
        Assert.Equal(_original, IconOf(webApp));
        Assert.Equal(new OriginalIcon(_taskbar, _original), Assert.Single(_config.Load().OriginalIcons));

        // Running again must not write to the file, or the watcher would never come to rest.
        var written = File.GetLastWriteTimeUtc(_taskbar);
        Assert.True(_applier.ApplyAll());
        Assert.Equal(written, File.GetLastWriteTimeUtc(_taskbar));
    }

    [Fact]
    public void PausedRulesAndMissingIconsChangeNothing()
    {
        _config.Update(config => config with { Rules = [config.Rules[0] with { IsPaused = true }] });
        Assert.True(_applier.ApplyAll());
        Assert.Equal(_original, IconOf(_taskbar));

        _config.Update(config => config with { Rules = [config.Rules[0] with { IsPaused = false }] });
        File.Delete(_icon.Path);
        Assert.True(_applier.ApplyAll());
        Assert.Equal(_original, IconOf(_taskbar));
    }

    [Fact]
    public void CopyOfAChangedShortcutRestoresToTheProgramsOwnIcon()
    {
        _applier.ApplyAll();
        var pinned = _temp.File(@"own\Pinned.lnk");
        File.Copy(_taskbar, pinned);

        _shortcuts.SetStoredIcon(pinned, _icon);

        Assert.Equal(new IconLocation("", 0), _shortcuts.Restore(pinned));
    }

    [Fact]
    public async Task IconComesBackAfterAnUpdaterReplacesTheShortcut()
    {
        _keeper.Start();
        await WaitFor(() => HasIcon(_taskbar), "the first check");

        // An updater deletes the shortcut and writes a new one.
        File.Delete(_taskbar);
        TestShortcut.Create(_taskbar, _original, "--source-shortcut-location=desktop");
        await WaitFor(() => HasIcon(_taskbar), "the replaced shortcut");

        // A new shortcut in a subfolder
        Directory.CreateDirectory(_temp.File(@"own\sub"));
        var added = TestShortcut.Create(_temp.File(@"own\sub\Brave.lnk"), _original, "");
        await WaitFor(() => HasIcon(added), "the new shortcut");
    }

    [Fact]
    public async Task FinishesWhenTurnedOff()
    {
        var finished = new TaskCompletionSource();
        _keeper.Finished += (_, _) => finished.SetResult();
        _keeper.Start();
        await WaitFor(() => HasIcon(_taskbar), "the first check");
        Assert.False(finished.Task.IsCompleted);

        _config.Update(config => config with { KeepIconsApplied = false });

        await finished.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    private IconLocation IconOf(string path) => _editor.Read(path).Icon;

    private bool HasIcon(string path)
    {
        try
        {
            return IconOf(path) == _icon;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
        {
            return false; // being written right now
        }
    }

    private static async Task WaitFor(Func<bool> condition, string what)
    {
        for (var i = 0; i < 200; i++)
        {
            if (condition())
            {
                return;
            }

            await Task.Delay(50);
        }

        Assert.Fail($"Timed out waiting for {what}");
    }
}
