using IconSwap.Core.Interop;

namespace IconSwap.Core;

public sealed class ShellNotifier : IShellNotifier
{
    public void ShortcutChanged(string shortcutPath)
    {
        Shell32.SHChangeNotify(Shell32.UpdateItem, Shell32.ItemIsPath, shortcutPath, 0);
        Shell32.SHChangeNotify(Shell32.AssociationsChanged, Shell32.ItemIsIdList, null, 0);
    }
}
