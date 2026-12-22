namespace IconSwap.Core;

/// <summary>Runs one of our admin-only command-line modes.</summary>
public interface IElevatedRunner
{
    /// <summary>Waits until it has finished. Returns false if the user declined the admin prompt.</summary>
    Task<bool> RunAsync(string mode, string ruleId);
}
