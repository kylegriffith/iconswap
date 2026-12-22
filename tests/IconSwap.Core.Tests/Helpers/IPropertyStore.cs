using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace IconSwap.Core.Tests.Helpers;

/// <summary>
/// Extra properties inside a .lnk, including the AppUserModelID. The app never needs this;
/// tests use it to prove that the ID is kept. Method order matters.
/// </summary>
[GeneratedComInterface]
[Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
internal partial interface IPropertyStore
{
    void GetCount(out uint count);
    void GetAt(uint index, out PropertyKey key);
    void GetValue(in PropertyKey key, out PropertyText value);
    void SetValue(in PropertyKey key, in PropertyText value);
    void Commit();
}

[StructLayout(LayoutKind.Sequential)]
internal struct PropertyKey(Guid format, uint id)
{
    public Guid Format = format;
    public uint Id = id;
}

/// <summary>Windows' PROPVARIANT, limited to the parts used for text values.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct PropertyText
{
    public const ushort UnicodeText = 31; // VT_LPWSTR

    public ushort Type;
    public ushort Reserved1;
    public ushort Reserved2;
    public ushort Reserved3;
    public nint Text;
    public nint Unused;
}
