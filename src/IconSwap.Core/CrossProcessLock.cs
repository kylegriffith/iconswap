using System.Security.Cryptography;
using System.Text;

namespace IconSwap.Core;

/// <summary>
/// Lets only one thread at a time use a file, even across processes: the window, the background
/// process and the elevated copy share the config and log files.
/// </summary>
internal sealed class CrossProcessLock(string path)
{
    // A Mutex with a name is shared by every process that uses the same name.
    private readonly Mutex _mutex = new(false, NameFor(path, "Lock"));

    /// <summary>A name for a Windows object that belongs to this file or folder.</summary>
    public static string NameFor(string path, string purpose)
    {
        // Names can't contain backslashes, so use a hash of the path. "Local" means this sign-in session.
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(path).ToUpperInvariant()));
        return $@"Local\IconSwap.{purpose}.{Convert.ToHexString(hash)[..16]}";
    }

    public T Run<T>(Func<T> action)
    {
        try
        {
            _mutex.WaitOne();
        }
        catch (AbandonedMutexException)
        {
            // The other process ended while holding the lock. We own it now, and because files are
            // replaced in one step, they are never half-written.
        }

        try
        {
            return action();
        }
        finally
        {
            _mutex.ReleaseMutex();
        }
    }

    public void Run(Action action) => Run(() =>
    {
        action();
        return true;
    });
}
