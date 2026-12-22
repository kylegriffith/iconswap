using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using IconSwap.Core.Interop;

namespace IconSwap.Core;

/// <summary>Asks Windows for the picture, which also works for Store apps and other special shortcuts.</summary>
public sealed class ShortcutImageReader : IShortcutImageReader
{
    public BitmapSource? Read(string shortcutPath, int size)
    {
        try
        {
            Marshal.ThrowExceptionForHR(Shell32.SHCreateItemFromParsingName(
                shortcutPath, 0, typeof(IShellItemImageFactory).GUID, out var item));
            item.GetImage(new ImageSize(size, size), Shell32.IconOnly, out var bitmap);
            try
            {
                var image = Imaging.CreateBitmapSourceFromHBitmap(
                    bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                // Frozen (read-only) images may be used by a different thread than the one that made them.
                image.Freeze();
                return image;
            }
            finally
            {
                // Windows allocated this memory; the garbage collector doesn't know about it.
                Gdi32.DeleteObject(bitmap);
            }
        }
        catch (Exception e) when (e is COMException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
