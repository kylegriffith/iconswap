namespace IconSwap.Core;

/// <summary>Changes and restores single shortcuts, remembering what each one looked like before.</summary>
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
        var icon = new IconLocation(icons.Import(imagePath), 0);
        SetStoredIcon(shortcutPath, icon);
        return icon;
    }

    /// <summary>Like <see cref="SetIcon"/>, for an icon that is already in the <see cref="IconStore"/>.</summary>
    public void SetStoredIcon(string shortcutPath, IconLocation icon)
    {
        shortcutPath = CheckShortcut(shortcutPath);

        // Save the backup before touching the shortcut, so a crash in between can't lose it.
        var isFirstChange = BackUp(shortcutPath);
        try
        {
            Change(shortcutPath, icon);
        }
        catch when (isFirstChange)
        {
            RemoveBackup(shortcutPath);
            throw;
        }
    }

    /// <summary>Puts back the icon the shortcut had before the first change, and returns it.</summary>
    public IconLocation Restore(string shortcutPath)
    {
        shortcutPath = CheckShortcut(shortcutPath);
        var original = FindOriginal(configStore.Load(), shortcutPath)
            ?? throw new InvalidOperationException($"IconSwap has not changed this shortcut: {shortcutPath}");

        Change(shortcutPath, original.Icon);
        RemoveBackup(shortcutPath);
        return original.Icon;
    }

    /// <summary>The shortcuts that can be restored.</summary>
    public IReadOnlySet<string> GetChangedShortcuts() =>
        configStore.Load().OriginalIcons.Select(entry => entry.ShortcutPath).ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Remembers the shortcut's current icon. Does nothing and returns false if there already is a
    /// backup, because the current icon would then be one of ours.
    /// </summary>
    internal bool BackUp(string shortcutPath)
    {
        if (FindOriginal(configStore.Load(), shortcutPath) is not null)
        {
            return false;
        }

        var icon = editor.Read(shortcutPath).Icon;
        if (icons.Contains(icon))
        {
            // Pinning a shortcut we changed copies our icon along with it, so that is not the
            // original. Fall back to the program's own icon.
            icon = new IconLocation("", 0);
        }

        var original = new OriginalIcon(shortcutPath, icon);
        // "with" copies a record with some values replaced, like dataclasses.replace().
        configStore.Update(config => config with { OriginalIcons = [.. config.OriginalIcons, original] });
        return true;
    }

    internal void RemoveBackup(string shortcutPath) =>
        configStore.Update(config => config with
        {
            OriginalIcons = [.. config.OriginalIcons.Where(entry => !IsFor(entry, shortcutPath))],
        });

    /// <summary>Changes the icon without looking at the backups.</summary>
    internal void Change(string shortcutPath, IconLocation icon)
    {
        var before = editor.Read(shortcutPath).Icon;
        editor.SetIcon(shortcutPath, icon);
        log.Write($"Changed {shortcutPath}: {before} -> {icon}");
        notifier.ShortcutChanged(shortcutPath);
    }

    internal static OriginalIcon? FindOriginal(AppConfig config, string shortcutPath) =>
        config.OriginalIcons.FirstOrDefault(entry => IsFor(entry, shortcutPath));

    private static bool IsFor(OriginalIcon entry, string shortcutPath) =>
        entry.ShortcutPath.Equals(shortcutPath, StringComparison.OrdinalIgnoreCase);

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
