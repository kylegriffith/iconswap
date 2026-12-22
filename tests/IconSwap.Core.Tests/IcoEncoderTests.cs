namespace IconSwap.Core.Tests;

public class IcoEncoderTests
{
    [Fact]
    public void WritesHeaderDirectoryAndImages()
    {
        var ico = IcoEncoder.Encode([new IcoFrame(16, [1, 2, 3]), new IcoFrame(256, [4, 5])]);

        byte[] expected =
        [
            0, 0, 1, 0, 2, 0,                                   // header: icon, 2 images
            16, 16, 0, 0, 1, 0, 32, 0, 3, 0, 0, 0, 38, 0, 0, 0, // 3 bytes at offset 38
            0, 0, 0, 0, 1, 0, 32, 0, 2, 0, 0, 0, 41, 0, 0, 0,   // 256 is stored as 0
            1, 2, 3,
            4, 5,
        ];
        Assert.Equal(expected, ico);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(257)]
    public void RejectsImpossibleSizes(int size)
    {
        Assert.Throws<ArgumentException>(() => IcoEncoder.Encode([new IcoFrame(size, [])]));
    }
}
