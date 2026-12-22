using System.Runtime.InteropServices;

namespace IconSwap.Core.Interop;

internal static partial class Gdi32
{
    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DeleteObject(nint handle);
}
