using System.Security.Cryptography;

namespace IconSwap.Core;

/// <summary>
/// Keeps our own copy of every icon in use, so shortcuts still work if the user moves or deletes
/// the image they picked.
/// </summary>
public sealed class IconStore(string folder)
{
    /// <summary>True if the icon is one of our stored copies.</summary>
    public bool Contains(IconLocation icon) =>
        icon.Path.StartsWith(Path.TrimEndingDirectorySeparator(folder) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    /// <summary>Converts the image if needed, stores it, and returns the path of the stored .ico.</summary>
    public string Import(string imagePath)
    {
        var ico = IconConverter.ToIco(File.ReadAllBytes(imagePath));

        // Windows caches icons by path. Putting a hash of the content in the name gives a changed
        // image a new path, so the old picture isn't shown.
        var hash = Convert.ToHexStringLower(SHA256.HashData(ico))[..12];
        var path = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(imagePath)}-{hash}.ico");

        if (!File.Exists(path))
        {
            Directory.CreateDirectory(folder);
            AtomicFile.Write(path, ico);
        }

        return path;
    }
}
