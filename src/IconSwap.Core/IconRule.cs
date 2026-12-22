namespace IconSwap.Core;

/// <summary>"Shortcuts to this program get this icon." Applied automatically from Phase 3 on.</summary>
public sealed record IconRule(string Id, string TargetPath, string IconPath)
{
    // Windows paths ignore upper and lower case.
    public bool Matches(ShortcutInfo shortcut) =>
        TargetPath.Length > 0 && TargetPath.Equals(shortcut.TargetPath, StringComparison.OrdinalIgnoreCase);
}
