using IconSwap.Core.Tests.Helpers;

namespace IconSwap.Core.Tests;

public class ShortcutScannerTests
{
    [Fact]
    public void FindsShortcutsAndSkipsDamagedOnes()
    {
        using var temp = new TempFolder();
        Directory.CreateDirectory(temp.File("sub"));
        TestShortcut.Create(temp.File("top.lnk"));
        TestShortcut.Create(temp.File(@"sub\nested.lnk"));
        File.WriteAllText(temp.File("damaged.lnk"), "not a shortcut");
        File.WriteAllText(temp.File("notes.txt"), "");
        var log = new FakeLog();
        var scanner = new ShortcutScanner(new ShortcutEditor(), log);

        var all = scanner.Scan([new(temp.Path, "Test", Recursive: true, NeedsAdmin: false)]);
        Assert.Equal(["nested", "top"], all.Select(found => found.Shortcut.Name).Order());
        Assert.Contains("damaged.lnk", Assert.Single(log.Messages));

        var topOnly = scanner.Scan([new(temp.Path, "Test", Recursive: false, NeedsAdmin: false)]);
        Assert.Equal("top", Assert.Single(topOnly).Shortcut.Name);

        Assert.Empty(scanner.Scan([new(temp.File("missing"), "Test", true, false)]));
    }

    [Fact]
    public void StandardFoldersAreUniqueAbsolutePaths()
    {
        var folders = ShortcutFolder.GetAll();

        Assert.All(folders, folder => Assert.True(Path.IsPathFullyQualified(folder.Path)));
        Assert.Equal(folders.Count, folders.Select(folder => folder.Path.ToUpperInvariant()).Distinct().Count());
        Assert.Contains(folders, folder => folder.NeedsAdmin);
    }
}
