using IconSwap.Core.Tests.Helpers;

namespace IconSwap.Core.Tests;

public class ShortcutEditorTests
{
    private readonly ShortcutEditor _editor = new();

    [Fact]
    public void ReadsTargetArgumentsAndIcon()
    {
        using var temp = new TempFolder();
        var path = TestShortcut.Create(temp.File("Example.lnk"), new IconLocation(@"C:\icons\a.ico", 2));

        var shortcut = _editor.Read(path);

        Assert.Equal("Example", shortcut.Name);
        Assert.Equal(TestShortcut.Target, shortcut.TargetPath, ignoreCase: true);
        Assert.Equal("--example \"two words\"", shortcut.Arguments);
        Assert.Equal(new IconLocation(@"C:\icons\a.ico", 2), shortcut.Icon);
    }

    [Fact]
    public void SetIconChangesOnlyTheIcon()
    {
        using var temp = new TempFolder();
        var path = TestShortcut.Create(temp.File("Example.lnk"));
        var before = _editor.Read(path);
        var detailsBefore = TestShortcut.ReadDetails(path);
        var icon = new IconLocation(@"C:\icons\ünïcode.ico", 0);

        _editor.SetIcon(path, icon);

        Assert.Equal(before with { Icon = icon }, _editor.Read(path));
        Assert.Equal(detailsBefore, TestShortcut.ReadDetails(path));
        Assert.Equal(
            (TestShortcut.AppId, TestShortcut.Description, TestShortcut.Hotkey, TestShortcut.Maximized),
            detailsBefore);
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData(@"C:\icons\a.dll", -101)]
    [InlineData(@"%SystemRoot%\System32\shell32.dll", 3)]
    public void OriginalIconSurvivesARoundTrip(string iconPath, int index)
    {
        using var temp = new TempFolder();
        var path = TestShortcut.Create(temp.File("Example.lnk"), new IconLocation(iconPath, index));
        var original = _editor.Read(path).Icon;

        _editor.SetIcon(path, new IconLocation(@"C:\icons\new.ico", 0));
        Assert.Equal(@"C:\icons\new.ico", _editor.Read(path).Icon.Path);
        _editor.SetIcon(path, original);

        Assert.Equal(original, _editor.Read(path).Icon);
        Assert.Equal(new IconLocation(iconPath, index), original);
    }
}
