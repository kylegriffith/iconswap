namespace IconSwap.Core;

/// <summary>The icon a shortcut had before IconSwap first changed it.</summary>
public sealed record OriginalIcon(string ShortcutPath, IconLocation Icon);
