using System.Runtime.InteropServices;

namespace IconSwap.Core;

/// <summary>
/// The part that runs as administrator. It only edits shortcuts in the all-users folders. The
/// normal app prepares the config beforehand and checks the outcome afterwards.
/// </summary>
public sealed class ElevatedChanges(
    IReadOnlyList<ShortcutFolder> folders,
    ShortcutScanner scanner,
    IconService shortcuts,
    ConfigStore configStore,
    IAppLog log)
{
    public const string ApplyMode = "--apply-elevated";
    public const string RestoreMode = "--restore-elevated";

    /// <summary>Returns true if every matching shortcut was changed.</summary>
    public bool Run(string mode, string ruleId)
    {
        var config = configStore.Load();
        var rule = config.Rules.FirstOrDefault(rule => rule.Id == ruleId);
        if (rule is null)
        {
            log.Write($"{mode}: there is no rule {ruleId}");
            return false;
        }

        var succeeded = true;
        foreach (var (shortcut, _) in scanner.Scan(folders.Where(folder => folder.NeedsAdmin)))
        {
            if (!rule.Matches(shortcut))
            {
                continue;
            }

            // The normal app backs up every shortcut it wants changed. Without a backup, leave it alone.
            if (IconService.FindOriginal(config, shortcut.ShortcutPath) is not { } original)
            {
                continue;
            }

            var icon = mode == ApplyMode ? new IconLocation(rule.IconPath, 0) : original.Icon;

            try
            {
                shortcuts.Change(shortcut.ShortcutPath, icon);
            }
            catch (Exception e) when (e is COMException or IOException or UnauthorizedAccessException)
            {
                log.Write($"Could not change {shortcut.ShortcutPath}: {e.Message}");
                succeeded = false;
            }
        }

        return succeeded;
    }
}
