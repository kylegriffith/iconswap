namespace IconSwap.Core;

/// <summary>
/// "Shortcuts that run this program with these arguments get this icon." Applied automatically
/// from Phase 3 on.
/// </summary>
/// <remarks>
/// Arguments count because web apps installed from a browser all run the browser's own program and
/// differ only in their arguments. Without them, a rule for the browser would change every web app.
/// </remarks>
public sealed record IconRule(string Id, string TargetPath, string Arguments, string IconPath)
{
    // Windows paths ignore upper and lower case. Arguments may not (web app IDs, for example).
    public bool Matches(ShortcutInfo shortcut) =>
        TargetPath.Length > 0
        && TargetPath.Equals(shortcut.TargetPath, StringComparison.OrdinalIgnoreCase)
        && Arguments.Trim() == shortcut.Arguments.Trim();
}
