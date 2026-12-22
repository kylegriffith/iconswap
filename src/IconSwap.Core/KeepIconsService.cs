using System.ComponentModel;

namespace IconSwap.Core;

/// <summary>Makes the startup entry and the background process match the settings.</summary>
public sealed class KeepIconsService(
    ConfigStore configStore, IStartupRegistration startup, IBackgroundProcess background, IAppLog log)
{
    /// <summary>What Windows runs at sign-in: this program in background mode.</summary>
    public static string StartupCommand => $"\"{Environment.ProcessPath}\" {BackgroundProcess.Mode}";

    /// <summary>
    /// Call after anything that may change <see cref="AppConfig.NeedsBackground"/>. Without any
    /// rules, IconSwap doesn't start with Windows.
    /// </summary>
    public void Update()
    {
        try
        {
            if (configStore.Load().NeedsBackground)
            {
                startup.Register(StartupCommand);
                background.EnsureRunning();
            }
            else
            {
                startup.Unregister(); // the background process notices the config change by itself
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or Win32Exception)
        {
            // Changing icons still works without it.
            log.Write($"Could not set up the background process: {e.Message}");
        }
    }
}
