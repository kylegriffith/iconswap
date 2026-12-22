namespace IconSwap.Core;

/// <summary>Changes and restores shortcut icons, remembering what each shortcut looked like before.</summary>
public sealed class IconService(
    IShortcutEditor editor,
    IShellNotifier notifier,
    IconStore icons,
    ConfigStore configStore,
    IAppLog log)
{
    /// <summary>Gives the shortcut a new icon and returns where that icon is stored.</summary>
    public IconLocation SetIcon(string shortcutPath, string imagePath)
    {
        shortcutPath = CheckShortcut(shortcutPath);
        var before = editor.Read(shortcutPath).Icon;
        var config = configStore.Load();
        var icon = new IconLocation(icons.Import(imagePath), 0);

        // Save the backup before touching the shortcut, so a crash in between can't lose it.
        // Only the first change is recorded; later ones would record our own icon.
        var isFirstChange = FindOriginal(config, shortcutPath) is null;
        if (isFirstChange)
        {
            // "with" copies a record with some values replaced, like dataclasses.replace().
            configStore.Save(config with
            {
                OriginalIcons = [.. config.OriginalIcons, new OriginalIcon(shortcutPath, before)],
            });
        }

        try
        {
            Change(shortcutPath, before, icon);
        }
        catch when (isFirstChange)
        {
            configStore.Save(config);
            throw;
        }

        return icon;
    }

    /// <summary>Puts back the icon the shortcut had before the first change, and returns it.</summary>
    public IconLocation Restore(string shortcutPath)
    {
        shortcutPath = CheckShortcut(shortcutPath);
        var config = configStore.Load();
        var original = FindOriginal(config, shortcutPath)
            ?? throw new InvalidOperationException($"IconSwap has not changed this shortcut: {shortcutPath}");

        Change(shortcutPath, editor.Read(shortcutPath).Icon, original.Icon);
        configStore.Save(config with
        {
            OriginalIcons = [.. config.OriginalIcons.Where(entry => entry != original)],
        });
        return original.Icon;
    }

    private void Change(string shortcutPath, IconLocation before, IconLocation after)
    {
        editor.SetIcon(shortcutPath, after);
        log.Write($"Changed {shortcutPath}: {before} -> {after}");
        notifier.ShortcutChanged(shortcutPath);
    }

    private static OriginalIcon? FindOriginal(AppConfig config, string shortcutPath) =>
        config.OriginalIcons.FirstOrDefault(
            entry => entry.ShortcutPath.Equals(shortcutPath, StringComparison.OrdinalIgnoreCase));

    private static string CheckShortcut(string shortcutPath)
    {
        var fullPath = Path.GetFullPath(shortcutPath);
        if (!Path.GetExtension(fullPath).Equals(".lnk", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"Not a shortcut (.lnk) file: {fullPath}");
        }

        return File.Exists(fullPath)
            ? fullPath
            : throw new FileNotFoundException($"Shortcut not found: {fullPath}");
    }
}
