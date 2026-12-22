using System.Runtime.InteropServices;

namespace IconSwap.App.ViewModels;

internal static class ExpectedErrors
{
    /// <summary>
    /// True for problems outside our control, such as a missing file. These are shown to the user;
    /// anything else is a bug and should reach the crash log.
    /// </summary>
    public static bool Includes(Exception e) =>
        e is IOException or InvalidDataException or UnauthorizedAccessException
            or InvalidOperationException or ArgumentException or COMException
            or System.ComponentModel.Win32Exception;
}
