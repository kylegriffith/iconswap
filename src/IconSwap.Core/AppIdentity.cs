using System.Text.RegularExpressions;

namespace IconSwap.Core;

/// <summary>
/// Decides which shortcuts belong to the same app: those that run the same program with the same
/// arguments. Two identities are equal when all their parts are.
/// </summary>
/// <remarks>
/// Arguments count because web apps installed from a browser all run the browser's own program and
/// differ only in their arguments. Changing the browser's icon must not change theirs.
/// </remarks>
public sealed partial record AppIdentity(string TargetPath, string Arguments, string ShortcutPath)
{
    public static AppIdentity For(ShortcutInfo shortcut)
    {
        // Windows paths ignore upper and lower case, so compare them all in upper case.
        // Shortcuts without a file target (File Explorer, Store apps) can only be told apart by path.
        return shortcut.TargetPath.Length == 0
            ? new AppIdentity("", "", shortcut.ShortcutPath.ToUpperInvariant())
            : new AppIdentity(
                shortcut.TargetPath.ToUpperInvariant(),
                PlacementArgument().Replace(shortcut.Arguments, "").Trim(),
                "");
    }

    /// <summary>
    /// Chromium browsers such as Brave note in each shortcut where it was placed, for example
    /// "--source-shortcut-location=desktop". It says nothing about which app is started.
    /// </summary>
    // [GeneratedRegex] turns the pattern into C# code while compiling.
    [GeneratedRegex(@"(^|\s+)--source-shortcut-location=\S*")]
    private static partial Regex PlacementArgument();
}
