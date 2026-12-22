using System.Runtime.InteropServices;

namespace IconSwap.Core.Interop;

/// <summary>Functions from shell32.dll. [LibraryImport] is C#'s equivalent of Python's ctypes.</summary>
internal static partial class Shell32
{
    public const int UpdateItem = 0x00002000;          // SHCNE_UPDATEITEM
    public const int AssociationsChanged = 0x08000000; // SHCNE_ASSOCCHANGED
    public const uint ItemIsIdList = 0x0000;           // SHCNF_IDLIST
    public const uint ItemIsPath = 0x0005;             // SHCNF_PATHW

    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    public static partial void SHChangeNotify(int eventId, uint flags, string? item1, nint item2);
}
