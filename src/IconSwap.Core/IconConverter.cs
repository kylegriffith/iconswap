using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace IconSwap.Core;

/// <summary>Turns a .png into a multi-size .ico. An image that is already an .ico is kept as it is.</summary>
public static class IconConverter
{
    public static IReadOnlyList<int> Sizes { get; } = [16, 24, 32, 48, 64, 256];

    public static byte[] ToIco(byte[] image)
    {
        // Goes by the content, not the file extension, which may be wrong.
        var decoder = Decode(image);
        return decoder switch
        {
            IconBitmapDecoder => image,
            PngBitmapDecoder => IcoEncoder.Encode([.. Sizes.Select(size => Resize(decoder.Frames[0], size))]),
            _ => throw new InvalidDataException("Only PNG and ICO images are supported."),
        };
    }

    private static BitmapDecoder Decode(byte[] image)
    {
        try
        {
            using var stream = new MemoryStream(image);
            // OnLoad reads everything now, so the stream can be closed afterwards.
            return BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        }
        catch (Exception e) when (e is NotSupportedException or FormatException or COMException or IOException or ArgumentException or OverflowException)
        {
            throw new InvalidDataException("The file is not a readable PNG or ICO image.", e);
        }
    }

    private static IcoFrame Resize(BitmapSource source, int size)
    {
        // Fit inside the square without distorting; any leftover space stays transparent.
        var scale = (double)size / Math.Max(source.PixelWidth, source.PixelHeight);
        var width = source.PixelWidth * scale;
        var height = source.PixelHeight * scale;

        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var context = visual.RenderOpen())
        {
            context.DrawImage(source, new Rect((size - width) / 2, (size - height) / 2, width, height));
        }

        // 96 DPI makes one WPF unit equal one pixel.
        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = new MemoryStream();
        encoder.Save(output);
        return new IcoFrame(size, output.ToArray());
    }
}
