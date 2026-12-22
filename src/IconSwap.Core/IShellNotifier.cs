namespace IconSwap.Core;

/// <summary>Tells Windows that a shortcut's icon changed.</summary>
public interface IShellNotifier
{
    void ShortcutChanged(string shortcutPath);
}
