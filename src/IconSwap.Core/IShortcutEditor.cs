namespace IconSwap.Core;

/// <summary>Reads shortcuts and changes their icons. An interface so tests can substitute a fake.</summary>
public interface IShortcutEditor
{
    ShortcutInfo Read(string shortcutPath);

    void SetIcon(string shortcutPath, IconLocation icon);
}
