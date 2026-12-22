namespace IconSwap.Core;

/// <summary>"Shortcuts of this app get this icon." Applied automatically from Phase 3 on.</summary>
public sealed record IconRule(string Id, AppIdentity App, string IconPath)
{
    public bool Matches(ShortcutInfo shortcut) => App == AppIdentity.For(shortcut);
}
