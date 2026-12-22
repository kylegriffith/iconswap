using System.Windows.Media;
using IconSwap.Core.Tests.Helpers;

namespace IconSwap.Core.Tests;

// xUnit creates a new instance of this class for every test and disposes it afterwards.
public sealed class IconServiceTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private readonly ShortcutEditor _editor = new();
    private readonly FakeNotifier _notifier = new();
    private readonly FakeLog _log = new();
    private readonly ConfigStore _config;
    private readonly string _shortcut;
    private readonly string _image;

    public IconServiceTests()
    {
        _config = new ConfigStore(_temp.File("config.json"));
        _shortcut = TestShortcut.Create(_temp.File("Example.lnk"), new IconLocation(@"C:\original.ico", 1));
        _image = _temp.File("logo.png");
        File.WriteAllBytes(_image, TestImage.Png(64, 64, Colors.Red));
    }

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void SetIconPointsAtOurOwnCopy()
    {
        var icon = Service(_editor).SetIcon(_shortcut, _image);
        File.Delete(_image);

        Assert.Equal(icon, _editor.Read(_shortcut).Icon);
        Assert.StartsWith(_temp.File("icons"), icon.Path);
        Assert.True(File.Exists(icon.Path));
        Assert.Equal([_shortcut], _notifier.Changed);
        Assert.Contains(@"C:\original.ico,1", Assert.Single(_log.Messages));
    }

    [Fact]
    public void RestoreAfterSeveralChangesReturnsTheFirstIcon()
    {
        var service = Service(_editor);
        service.SetIcon(_shortcut, _image);
        File.WriteAllBytes(_image, TestImage.Png(64, 64, Colors.Blue));
        // Different case, same file: must not count as a new shortcut.
        service.SetIcon(_shortcut.ToUpperInvariant(), _image);

        service.Restore(_shortcut);

        Assert.Equal(new IconLocation(@"C:\original.ico", 1), _editor.Read(_shortcut).Icon);
        Assert.Empty(_config.Load().OriginalIcons);
        Assert.Throws<InvalidOperationException>(() => service.Restore(_shortcut));
    }

    [Fact]
    public void ChangedImageWithTheSameNameGetsANewPath()
    {
        var service = Service(_editor);
        var first = service.SetIcon(_shortcut, _image);
        File.WriteAllBytes(_image, TestImage.Png(64, 64, Colors.Blue));

        Assert.NotEqual(first, service.SetIcon(_shortcut, _image));
    }

    [Fact]
    public void FailedChangeLeavesNoBackupBehind()
    {
        Assert.Throws<UnauthorizedAccessException>(
            () => Service(new ReadOnlyEditor(_editor)).SetIcon(_shortcut, _image));

        Assert.Empty(_config.Load().OriginalIcons);
        Assert.Empty(_notifier.Changed);
    }

    [Fact]
    public void BadInputChangesNothing()
    {
        var before = File.ReadAllBytes(_shortcut);
        var notAnImage = _temp.File("fake.png");
        File.WriteAllText(notAnImage, "text");
        var service = Service(_editor);

        Assert.Throws<InvalidDataException>(() => service.SetIcon(_shortcut, notAnImage));
        Assert.Throws<ArgumentException>(() => service.SetIcon(_image, _image));
        Assert.Throws<FileNotFoundException>(() => service.SetIcon(_temp.File("missing.lnk"), _image));

        Assert.Equal(before, File.ReadAllBytes(_shortcut));
        Assert.Empty(_config.Load().OriginalIcons);
    }

    private IconService Service(IShortcutEditor editor) =>
        new(editor, _notifier, new IconStore(_temp.File("icons")), _config, _log);

    /// <summary>Behaves like a shortcut that only an administrator may change.</summary>
    private sealed class ReadOnlyEditor(IShortcutEditor inner) : IShortcutEditor
    {
        public ShortcutInfo Read(string shortcutPath) => inner.Read(shortcutPath);

        public void SetIcon(string shortcutPath, IconLocation icon) => throw new UnauthorizedAccessException();
    }
}
