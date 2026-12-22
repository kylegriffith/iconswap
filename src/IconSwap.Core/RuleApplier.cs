using System.Runtime.InteropServices;

namespace IconSwap.Core;

/// <summary>Gives every shortcut that has a rule its icon again.</summary>
public sealed class RuleApplier(
    IReadOnlyList<ShortcutFolder> folders,
    ShortcutScanner scanner,
    IconService shortcuts,
    ConfigStore configStore,
    IAppLog log)
{
    /// <summary>
    /// Changes only shortcuts that don't have the right icon yet. Skips all-users shortcuts, which
    /// would need an admin prompt. Returns false if something failed and is worth trying again.
    /// </summary>
    public bool ApplyAll()
    {
        var rules = configStore.Load().Rules.Where(rule => !rule.IsPaused).ToList();
        if (rules.Count == 0)
        {
            return true;
        }

        var succeeded = true;
        foreach (var (shortcut, _) in scanner.Scan(folders.Where(folder => !folder.NeedsAdmin)))
        {
            var rule = rules.Find(rule => rule.Matches(shortcut));
            if (rule is null || shortcut.Icon == new IconLocation(rule.IconPath, 0))
            {
                continue;
            }

            if (!File.Exists(rule.IconPath))
            {
                log.Write($"Can't re-apply the icon of {shortcut.ShortcutPath}: {rule.IconPath} is missing");
                continue;
            }

            try
            {
                shortcuts.SetStoredIcon(shortcut.ShortcutPath, new IconLocation(rule.IconPath, 0));
            }
            catch (Exception e) when (e is COMException or IOException or UnauthorizedAccessException)
            {
                log.Write($"Could not re-apply the icon of {shortcut.ShortcutPath}: {e.Message}");
                succeeded = false;
            }
        }

        return succeeded;
    }
}
