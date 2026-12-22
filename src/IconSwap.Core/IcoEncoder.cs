namespace IconSwap.Core;

/// <summary>
/// Writes the .ico format: a 6-byte header, a 16-byte directory entry per image, then the images.
/// All numbers are little-endian, which is what BinaryWriter writes.
/// </summary>
public static class IcoEncoder
{
    private const int HeaderLength = 6;
    private const int EntryLength = 16;

    public static byte[] Encode(IReadOnlyList<IcoFrame> frames)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);

        writer.Write((ushort)0); // reserved
        writer.Write((ushort)1); // 1 = icon, 2 = cursor
        writer.Write((ushort)frames.Count);

        var imageOffset = HeaderLength + (EntryLength * frames.Count);
        foreach (var frame in frames)
        {
            if (frame.Size is < 1 or > 256)
            {
                throw new ArgumentException($"Icon size {frame.Size} is not between 1 and 256.", nameof(frames));
            }

            // Width and height are one byte each, so 256 doesn't fit and is stored as 0.
            var size = (byte)(frame.Size == 256 ? 0 : frame.Size);
            writer.Write(size);
            writer.Write(size);
            writer.Write((byte)0);    // palette colors (none)
            writer.Write((byte)0);    // reserved
            writer.Write((ushort)1);  // color planes
            writer.Write((ushort)32); // bits per pixel
            writer.Write(frame.Png.Length);
            writer.Write(imageOffset);
            imageOffset += frame.Png.Length;
        }

        foreach (var frame in frames)
        {
            writer.Write(frame.Png);
        }

        writer.Flush();
        return stream.ToArray();
    }
}
