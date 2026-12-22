namespace IconSwap.Core;

/// <summary>"Shortcuts of this app get this icon." The background process keeps rules applied.</summary>
public sealed record IconRule(string Id, AppIdentity App, string IconPath)
{
    /// <summary>
    /// True while an app is being restored or an admin prompt is open. The background process
    /// ignores paused rules; otherwise it would undo a restore that is still in progress.
    /// </summary>
    public bool IsPaused { get; init; }

    public bool Matches(ShortcutInfo shortcut) => App == AppIdentity.For(shortcut);
}
