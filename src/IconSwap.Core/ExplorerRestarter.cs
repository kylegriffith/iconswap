using System.Diagnostics;
using IconSwap.Core.Interop;

namespace IconSwap.Core;

public sealed class ExplorerRestarter : IExplorerRestarter
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    // "await" pauses this method without blocking the thread, as in Python and JavaScript.
    public async Task RestartAsync()
    {
        // Only stop the Explorer that owns the taskbar and desktop.
        var shellWindow = User32.GetShellWindow();
        if (shellWindow != 0)
        {
            _ = User32.GetWindowThreadProcessId(shellWindow, out var processId);
            using var explorer = Process.GetProcessById((int)processId);
            explorer.Kill();
            await explorer.WaitForExitAsync();
        }

        // Windows normally starts Explorer again by itself. Starting it too early would open a
        // folder window instead, so give Windows some time first.
        var waited = Stopwatch.StartNew();
        while (User32.GetShellWindow() == 0)
        {
            if (waited.Elapsed > _timeout)
            {
                using var started = Process.Start(
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"));
                return;
            }

            await Task.Delay(100);
        }
    }
}
