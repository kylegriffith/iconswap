namespace IconSwap.Core;

/// <summary>A shortcut and the folder it was found in.</summary>
public sealed record ScannedShortcut(ShortcutInfo Shortcut, ShortcutFolder Folder);
