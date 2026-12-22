namespace IconSwap.Core;

/// <summary>Finds the .png and .ico files in the bundled and custom icon folders.</summary>
public static class IconLibrary
{
    /// <summary>The icons that are installed together with the app.</summary>
    public static string BundledFolder { get; } = Path.Combine(AppContext.BaseDirectory, "assets", "icons");

    public static IReadOnlyList<IconFile> Find(IEnumerable<string> folders)
    {
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };

        // Skips folders that are gone, for example on an unplugged drive.
        return [.. folders
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*", options))
            .Where(IsImage)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => new IconFile(path))
            .OrderBy(icon => icon.Name, StringComparer.CurrentCultureIgnoreCase)];
    }

    private static bool IsImage(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".png" or ".ico";
}
