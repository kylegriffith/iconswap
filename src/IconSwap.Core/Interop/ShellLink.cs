using System.Runtime.InteropServices;

namespace IconSwap.Core.Interop;

/// <summary>Creates Windows' built-in shortcut object.</summary>
internal static partial class ShellLink
{
    private const uint InProcessServer = 1;

    private static readonly Guid _classId = new("00021401-0000-0000-C000-000000000046");

    /// <summary>
    /// Creates an empty shortcut in memory. Cast the result to <see cref="IPersistFile"/> to load or save it.
    /// </summary>
    public static IShellLinkW Create()
    {
        Marshal.ThrowExceptionForHR(
            CoCreateInstance(_classId, 0, InProcessServer, typeof(IShellLinkW).GUID, out var link));
        return link;
    }

    [LibraryImport("ole32.dll")]
    private static partial int CoCreateInstance(
        in Guid classId, nint outer, uint context, in Guid interfaceId, out IShellLinkW instance);
}
