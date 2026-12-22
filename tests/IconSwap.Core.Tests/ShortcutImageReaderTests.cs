using System.Windows.Media;
using IconSwap.Core.Tests.Helpers;

namespace IconSwap.Core.Tests;

public class ShortcutImageReaderTests
{
    [Fact]
    public void ReadsTheCurrentIconWithTransparency()
    {
        using var temp = new TempFolder();
        File.WriteAllBytes(temp.File("a.ico"), IconConverter.ToIco(TestImage.Png(200, 100, Colors.Red)));
        var shortcut = TestShortcut.Create(temp.File("a.lnk"), new IconLocation(temp.File("a.ico"), 0));

        var image = new ShortcutImageReader().Read(shortcut, 48);

        Assert.NotNull(image);
        Assert.Equal(48, image.PixelWidth);
        Assert.Equal(Colors.Red, TestImage.PixelAt(image, 24, 24));
        Assert.Equal(0, TestImage.PixelAt(image, 24, 2).A);
    }

    [Fact]
    public void MissingFileGivesNull()
    {
        Assert.Null(new ShortcutImageReader().Read(@"C:\does not exist\a.lnk", 48));
    }
}
