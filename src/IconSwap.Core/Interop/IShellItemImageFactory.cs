using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace IconSwap.Core.Interop;

/// <summary>Gives us the picture Windows shows for a file. The caller must delete the bitmap.</summary>
[GeneratedComInterface]
[Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B")]
internal partial interface IShellItemImageFactory
{
    void GetImage(ImageSize size, uint flags, out nint bitmap);
}

[StructLayout(LayoutKind.Sequential)]
internal struct ImageSize(int width, int height)
{
    public int Width = width;
    public int Height = height;
}
