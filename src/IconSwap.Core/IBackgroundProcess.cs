namespace IconSwap.Core;

/// <summary>The second copy of the app that keeps icons applied while the window is closed.</summary>
public interface IBackgroundProcess
{
    /// <summary>Starts it if it isn't running yet. It stops by itself when it has nothing to do.</summary>
    void EnsureRunning();
}
