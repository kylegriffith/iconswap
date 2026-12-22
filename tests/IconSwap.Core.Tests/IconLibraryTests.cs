using IconSwap.Core.Tests.Helpers;

namespace IconSwap.Core.Tests;

public class IconLibraryTests
{
    [Fact]
    public void FindsImagesInSubfoldersSortedByName()
    {
        using var temp = new TempFolder();
        Directory.CreateDirectory(temp.File("sub"));
        foreach (var name in new[] { "b.png", @"sub\A.ICO", "notes.txt", "c.jpg" })
        {
            File.WriteAllText(temp.File(name), "");
        }

        // The same folder twice and a missing folder must not cause duplicates or errors.
        var icons = IconLibrary.Find([temp.Path, temp.Path, temp.File("missing")]);

        Assert.Equal(["A", "b"], icons.Select(icon => icon.Name));
    }
}
