using System.ComponentModel;
using System.Diagnostics;

namespace IconSwap.Core;

/// <summary>Starts a second copy of this program as administrator, which makes Windows ask the user.</summary>
public sealed class ElevatedRunner : IElevatedRunner
{
    private const int CancelledByUser = 1223; // ERROR_CANCELLED

    public async Task<bool> RunAsync(string mode, string ruleId)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!)
        {
            UseShellExecute = true,
            Verb = "runas", // shows the UAC prompt
            ArgumentList = { mode, ruleId },
        };

        try
        {
            using var process = Process.Start(start)!;
            await process.WaitForExitAsync();
            return true;
        }
        catch (Win32Exception e) when (e.NativeErrorCode == CancelledByUser)
        {
            return false;
        }
    }
}
