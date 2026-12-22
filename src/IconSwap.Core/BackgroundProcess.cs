using System.Diagnostics;

namespace IconSwap.Core;

public sealed class BackgroundProcess(AppPaths paths) : IBackgroundProcess
{
    public const string Mode = "--background";

    /// <summary>The background process holds a mutex with this name, which shows that it is running.</summary>
    public static string MutexName(AppPaths paths) => CrossProcessLock.NameFor(paths.Root, "Background");

    public static string ShowWindowEventName(AppPaths paths) => CrossProcessLock.NameFor(paths.Root, "ShowWindow");

    public void EnsureRunning()
    {
        if (Mutex.TryOpenExisting(MutexName(paths), out var running))
        {
            running.Dispose();
            return;
        }

        using var process = Process.Start(Environment.ProcessPath!, Mode);
    }
}
