using IconSwap.Core.Interop;

namespace IconSwap.Core;

/// <summary>
/// Edits existing .lnk files through Windows' own shortcut object, so everything except the icon
/// (target, arguments, AppUserModelID and so on) is kept.
/// </summary>
public sealed class ShortcutEditor : IShortcutEditor
{
    private const uint ReadOnly = 0x0;  // STGM_READ
    private const uint ReadWrite = 0x2; // STGM_READWRITE

    // Generous: Windows limits a path in a shortcut to 260 characters, but arguments can be longer.
    private const int BufferLength = 32 * 1024;

    // "unsafe" allows pointers, which Windows needs so it can write text into our buffer.
    private unsafe delegate void FillBuffer(char* buffer, int length);

    public unsafe ShortcutInfo Read(string shortcutPath)
    {
        var link = Load(shortcutPath, ReadOnly);
        var iconIndex = 0;

        return new ShortcutInfo(
            shortcutPath,
            ReadText((buffer, length) => link.GetPath(buffer, length, 0, 0)),
            ReadText(link.GetArguments),
            ReadText(link.GetWorkingDirectory),
            new IconLocation(
                ReadText((buffer, length) => link.GetIconLocation(buffer, length, out iconIndex)),
                iconIndex));
    }

    public void SetIcon(string shortcutPath, IconLocation icon)
    {
        var link = Load(shortcutPath, ReadWrite);
        link.SetIconLocation(icon.Path, icon.Index);
        ((IPersistFile)link).Save(shortcutPath, true);
    }

    private static IShellLinkW Load(string shortcutPath, uint mode)
    {
        // Both interfaces belong to the same COM object; the cast asks it for the other one.
        var link = ShellLink.Create();
        ((IPersistFile)link).Load(shortcutPath, mode);
        return link;
    }

    private static unsafe string ReadText(FillBuffer fill)
    {
        var buffer = new char[BufferLength];

        // "fixed" stops the garbage collector from moving the array while Windows writes to it.
        fixed (char* pointer = buffer)
        {
            fill(pointer, buffer.Length);
            return new string(pointer); // stops at the terminating zero
        }
    }
}
