using System.Runtime.InteropServices;
using IconSwap.Core;

const string Usage = """
    Usage:
      IconSwap.Cli list [text]          List shortcuts, optionally only those containing text
      IconSwap.Cli set <lnk> <image>    Change a shortcut's icon to a .png or .ico
      IconSwap.Cli restore <lnk>        Put the original icon back
    """;

var paths = AppPaths.ForCurrentUser();
var log = new FileLog(paths.LogsFolder, TimeProvider.System);
var editor = new ShortcutEditor();
var service = new IconService(
    editor, new ShellNotifier(), new IconStore(paths.IconsFolder), new ConfigStore(paths.ConfigFile), log);

try
{
    // List patterns: each case matches the number of arguments and their values.
    switch (args)
    {
        case ["list"]:
            List("");
            return 0;
        case ["list", var text]:
            List(text);
            return 0;
        case ["set", var shortcut, var image]:
            Console.WriteLine($"Icon is now {service.SetIcon(shortcut, image)}");
            return 0;
        case ["restore", var shortcut]:
            Console.WriteLine($"Icon restored to {service.Restore(shortcut)}");
            return 0;
        case ["help" or "--help" or "-h"]:
            Console.WriteLine(Usage);
            return 0;
        default:
            Console.Error.WriteLine(Usage);
            return 2;
    }
}
catch (UnauthorizedAccessException e)
{
    Console.Error.WriteLine($"Access denied. Shortcuts for all users need an administrator. {e.Message}");
    return 1;
}
catch (Exception e) when (e is IOException or InvalidDataException or InvalidOperationException or ArgumentException or COMException)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}

void List(string text)
{
    var shortcuts = new ShortcutScanner(editor, log).Scan(ShortcutFolder.GetAll())
        .Where(found => found.Shortcut.ShortcutPath.Contains(text, StringComparison.OrdinalIgnoreCase)
            || found.Shortcut.TargetPath.Contains(text, StringComparison.OrdinalIgnoreCase))
        .OrderBy(found => found.Shortcut.Name, StringComparer.CurrentCultureIgnoreCase);

    foreach (var (shortcut, folder) in shortcuts)
    {
        Console.WriteLine($"{shortcut.Name}  [{folder.Label}{(folder.NeedsAdmin ? ", needs admin" : "")}]");
        Console.WriteLine($"  shortcut: {shortcut.ShortcutPath}");
        Console.WriteLine($"  target:   {(shortcut.TargetPath.Length == 0 ? "(not a file)" : shortcut.TargetPath)} {shortcut.Arguments}");
        Console.WriteLine($"  icon:     {shortcut.Icon}");
    }
}
