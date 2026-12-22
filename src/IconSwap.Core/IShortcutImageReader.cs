using System.Windows.Media.Imaging;

namespace IconSwap.Core;

/// <summary>Gets the picture a shortcut currently shows.</summary>
public interface IShortcutImageReader
{
    /// <summary>Returns null if Windows can't provide a picture.</summary>
    BitmapSource? Read(string shortcutPath, int size);
}
