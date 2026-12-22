using Microsoft.Win32;

namespace IconSwap.Core;

/// <summary>Uses the "Run" list in the user's own part of the registry, which needs no admin rights.</summary>
public sealed class StartupRegistration(string keyPath) : IStartupRegistration
{
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    private const string ValueName = "IconSwap";

    public void Register(string command)
    {
        using var key = Registry.CurrentUser.CreateSubKey(keyPath);
        if (key.GetValue(ValueName) as string != command)
        {
            key.SetValue(ValueName, command);
        }
    }

    public void Unregister()
    {
        using var key = Registry.CurrentUser.OpenSubKey(keyPath, writable: true);
        key?.DeleteValue(ValueName, throwOnMissingValue: false);
    }

    /// <summary>
    /// Removes the entry only if it has exactly this command, so uninstalling doesn't remove the entry
    /// of another copy of the app.
    /// </summary>
    public void UnregisterCommand(string command)
    {
        using var key = Registry.CurrentUser.OpenSubKey(keyPath);
        if (key?.GetValue(ValueName) as string == command)
        {
            Unregister();
        }
    }
}
