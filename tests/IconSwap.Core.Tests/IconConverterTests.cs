using System.Windows.Media;
using System.Windows.Media.Imaging;
using IconSwap.Core.Tests.Helpers;

namespace IconSwap.Core.Tests;

public class IconConverterTests
{
    [Fact]
    public void PngBecomesAnIcoThatWindowsCanDecodeInEverySize()
    {
        var ico = IconConverter.ToIco(TestImage.Png(300, 300, Colors.Red));

        var decoder = BitmapDecoder.Create(new MemoryStream(ico), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

        Assert.IsType<IconBitmapDecoder>(decoder);
        Assert.Equal([16, 24, 32, 48, 64, 256], decoder.Frames.Select(frame => frame.PixelWidth).Order());
        Assert.All(decoder.Frames, frame =>
        {
            Assert.Equal(frame.PixelWidth, frame.PixelHeight);
            Assert.Equal(Colors.Red, TestImage.PixelAt(frame, frame.PixelWidth / 2, frame.PixelHeight / 2));
        });
    }

    [Fact]
    public void WideImageIsCenteredWithTransparentSpace()
    {
        var ico = IconConverter.ToIco(TestImage.Png(200, 100, Colors.Blue));

        var decoder = BitmapDecoder.Create(new MemoryStream(ico), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        var large = decoder.Frames.Single(frame => frame.PixelWidth == 256);

        Assert.Equal(0, TestImage.PixelAt(large, 128, 10).A);
        Assert.Equal(0, TestImage.PixelAt(large, 128, 245).A);
        Assert.Equal(Colors.Blue, TestImage.PixelAt(large, 128, 128));
    }

    [Fact]
    public void IcoIsKeptUnchanged()
    {
        var ico = IconConverter.ToIco(TestImage.Png(16, 16, Colors.Red));

        Assert.Equal(ico, IconConverter.ToIco(ico));
    }

    [Theory]
    [InlineData("")]
    [InlineData("this is not an image")]
    public void OtherFilesAreRejected(string content)
    {
        Assert.Throws<InvalidDataException>(() => IconConverter.ToIco(System.Text.Encoding.UTF8.GetBytes(content)));
    }
}
