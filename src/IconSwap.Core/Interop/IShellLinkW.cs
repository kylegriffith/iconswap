using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace IconSwap.Core.Interop;

/// <summary>Windows' own interface for the contents of a .lnk file.</summary>
/// <remarks>
/// COM interop: Windows finds these methods by position, not by name, so every method must be
/// declared in exactly this order, even the ones we never call. [GeneratedComInterface] makes the
/// compiler generate the code that translates between C# and Windows. Failures become exceptions.
/// </remarks>
[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
[Guid("000214F9-0000-0000-C000-000000000046")]
internal unsafe partial interface IShellLinkW
{
    void GetPath(char* buffer, int bufferLength, nint findData, uint flags);
    void GetIDList(out nint idList);
    void SetIDList(nint idList);
    void GetDescription(char* buffer, int bufferLength);
    void SetDescription(string description);
    void GetWorkingDirectory(char* buffer, int bufferLength);
    void SetWorkingDirectory(string directory);
    void GetArguments(char* buffer, int bufferLength);
    void SetArguments(string arguments);
    void GetHotkey(out ushort hotkey);
    void SetHotkey(ushort hotkey);
    void GetShowCmd(out int showCommand);
    void SetShowCmd(int showCommand);
    void GetIconLocation(char* buffer, int bufferLength, out int iconIndex);
    void SetIconLocation(string iconPath, int iconIndex);
    void SetRelativePath(string path, uint reserved);
    void Resolve(nint window, uint flags);
    void SetPath(string path);
}
