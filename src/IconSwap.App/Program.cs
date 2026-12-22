using IconSwap.Core;
using Velopack;

namespace IconSwap.App;

public static class Program
{
    // WPF requires a "single-threaded apartment", an old Windows rule for user interfaces.
    [STAThread]
    public static int Main()
    {
        // Must come first. While installing, updating or uninstalling, Velopack starts the app with
        // special arguments; Run() then does its work and ends the process before any window opens.
        VelopackApp.Build()
            // Updates are installed only when the user clicks the button. Otherwise one could start
            // while the background or administrator copy is working.
            .SetAutoApplyOnStartup(false)
            .OnBeforeUninstallFastCallback(_ =>
                new StartupRegistration(StartupRegistration.RunKey).UnregisterCommand(KeepIconsService.StartupCommand))
            .Run();

        var app = new App();
        app.InitializeComponent();
        return app.Run();
    }
}
