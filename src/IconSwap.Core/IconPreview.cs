using System.Windows.Media.Imaging;

namespace IconSwap.Core;

/// <summary>Loads pictures of an image file as they would look when used as an icon.</summary>
public static class IconPreview
{
    /// <summary>
    /// Returns one picture per requested size. If the icon lacks a size, the next larger one is used.
    /// </summary>
    public static IReadOnlyList<BitmapSource> Load(string imagePath, params IReadOnlyList<int> sizes)
    {
        // Converting first means the preview shows exactly what will be applied.
        using var stream = new MemoryStream(IconConverter.ToIco(File.ReadAllBytes(imagePath)));
        var frames = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames
            .OrderBy(frame => frame.PixelWidth)
            .ThenByDescending(frame => frame.Format.BitsPerPixel) // old icons repeat sizes with fewer colors
            .ToList();

        return [.. sizes.Select(size =>
        {
            var frame = frames.Find(frame => frame.PixelWidth >= size) ?? frames[^1];
            frame.Freeze();
            return frame;
        })];
    }
}
