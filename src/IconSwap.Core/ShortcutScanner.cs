using System.Runtime.InteropServices;

namespace IconSwap.Core;

/// <summary>Finds every readable shortcut in the given folders.</summary>
public sealed class ShortcutScanner(IShortcutEditor editor, IAppLog log)
{
    public IReadOnlyList<ScannedShortcut> Scan(IEnumerable<ShortcutFolder> folders)
    {
        var found = new List<ScannedShortcut>();

        foreach (var folder in folders.Where(folder => Directory.Exists(folder.Path)))
        {
            var options = new EnumerationOptions
            {
                RecurseSubdirectories = folder.Recursive,
                IgnoreInaccessible = true,
            };

            foreach (var path in Directory.EnumerateFiles(folder.Path, "*.lnk", options))
            {
                try
                {
                    found.Add(new ScannedShortcut(editor.Read(path), folder));
                }
                catch (Exception e) when (e is COMException or IOException or UnauthorizedAccessException)
                {
                    // One damaged shortcut shouldn't hide all the others.
                    log.Write($"Skipped unreadable shortcut {path}: {e.Message}");
                }
            }
        }

        return found;
    }
}
