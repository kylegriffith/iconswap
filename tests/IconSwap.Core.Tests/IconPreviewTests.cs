using System.Windows.Media;
using IconSwap.Core.Tests.Helpers;

namespace IconSwap.Core.Tests;

public class IconPreviewTests
{
    [Fact]
    public void PngPreviewHasTheRequestedSizes()
    {
        using var temp = new TempFolder();
        File.WriteAllBytes(temp.File("a.png"), TestImage.Png(100, 100, Colors.Red));

        var images = IconPreview.Load(temp.File("a.png"), 16, 32, 256);

        Assert.Equal([16, 32, 256], images.Select(image => image.PixelWidth));
        Assert.All(images, image => Assert.True(image.IsFrozen));
    }

    [Fact]
    public void MissingSizesUseTheNextLargerOrLargestPicture()
    {
        using var temp = new TempFolder();
        File.WriteAllBytes(temp.File("a.ico"), IcoEncoder.Encode(
        [
            new IcoFrame(48, TestImage.Png(48, 48, Colors.Red)),
            new IcoFrame(24, TestImage.Png(24, 24, Colors.Red)),
        ]));

        var images = IconPreview.Load(temp.File("a.ico"), 16, 32, 256);

        Assert.Equal([24, 48, 48], images.Select(image => image.PixelWidth));
    }
}
