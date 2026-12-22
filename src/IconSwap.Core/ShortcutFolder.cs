namespace IconSwap.Core;

/// <summary>A folder to scan. All-users folders can only be edited by an administrator.</summary>
public sealed record ShortcutFolder(string Path, string Label, bool Recursive, bool NeedsAdmin)
{
    public const string TaskbarLabel = "Taskbar";

    /// <summary>The folders Windows uses for the Start Menu, desktop and taskbar.</summary>
    /// <remarks>
    /// GetFolderPath calls Windows' SHGetKnownFolderPath, so redirected folders (such as a
    /// Desktop moved to OneDrive) are found.
    /// </remarks>
    public static IReadOnlyList<ShortcutFolder> GetAll()
    {
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        var profileDesktop = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Desktop");
        // The taskbar's folder has no known-folder entry in .NET, so build it from %AppData%.
        var taskbar = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Microsoft", "Internet Explorer", "Quick Launch", "User Pinned", "TaskBar");

        ShortcutFolder[] folders =
        [
            new(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Start Menu", true, false),
            new(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "Start Menu (all users)", true, true),
            new(desktop, "Desktop", false, false),
            new(profileDesktop, "Desktop", false, false),
            new(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), "Desktop (all users)", false, true),
            new(taskbar, TaskbarLabel, false, false),
        ];

        // The two Desktop paths are the same unless the Desktop was redirected.
        return [.. folders
            .Where(folder => folder.Path.Length > 0)
            .DistinctBy(folder => folder.Path, StringComparer.OrdinalIgnoreCase)];
    }
}
