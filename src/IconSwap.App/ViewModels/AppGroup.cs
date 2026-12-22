using System.Diagnostics;
using IconSwap.Core;

namespace IconSwap.App.ViewModels;

/// <summary>A heading in the shortcut list. Shortcuts to the same program share one.</summary>
public sealed record AppGroup(string TargetPath, string Name)
{
    public static AppGroup For(ShortcutInfo shortcut)
    {
        var target = shortcut.TargetPath;
        if (target.Length == 0)
        {
            return new AppGroup("", "Windows and Store apps");
        }

        // The program's own display name, such as "Google Chrome" for chrome.exe.
        var description = File.Exists(target) ? FileVersionInfo.GetVersionInfo(target).FileDescription : null;
        var name = string.IsNullOrWhiteSpace(description) ? Path.GetFileNameWithoutExtension(target) : description.Trim();

        // Upper case, because records compare text exactly but Windows paths ignore case.
        return new AppGroup(target.ToUpperInvariant(), name);
    }
}
