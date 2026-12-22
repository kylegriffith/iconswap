using System.Runtime.InteropServices;

namespace IconSwap.Core.Interop;

internal static partial class User32
{
    /// <summary>The desktop window owned by Explorer, or 0 while Explorer isn't running.</summary>
    [LibraryImport("user32.dll")]
    public static partial nint GetShellWindow();

    [LibraryImport("user32.dll")]
    public static partial uint GetWindowThreadProcessId(nint window, out uint processId);
}
