using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace IconSwap.Core.Interop;

/// <summary>Loads and saves a COM object, here a shortcut, from and to a file. Method order matters.</summary>
[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
[Guid("0000010B-0000-0000-C000-000000000046")]
internal partial interface IPersistFile
{
    void GetClassID(out Guid classId);

    // PreserveSig returns the raw result code instead of turning failures into exceptions.
    [PreserveSig]
    int IsDirty();

    void Load(string fileName, uint mode);
    void Save(string? fileName, [MarshalAs(UnmanagedType.Bool)] bool remember);
    void SaveCompleted(string fileName);
    void GetCurFile(out nint fileName);
}
