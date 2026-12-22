using IconSwap.Core.Tests.Helpers;
using Microsoft.Win32;

namespace IconSwap.Core.Tests;

public class KeepIconsServiceTests
{
    private static readonly IconRule _rule = new("1", new AppIdentity(@"C:\A.EXE", "", ""), @"C:\a.ico");

    [Theory]
    [InlineData(true, true, false, true)]
    [InlineData(false, true, false, false)]
    [InlineData(true, false, false, false)] // nothing to keep, so don't start with Windows
    [InlineData(true, true, true, false)]
    public void RunsOnlyWhenThereIsSomethingToKeep(bool isOn, bool hasRule, bool isPaused, bool expected)
    {
        using var temp = new TempFolder();
        var config = new ConfigStore(temp.File("config.json"));
        config.Save(new AppConfig { KeepIconsApplied = isOn, Rules = hasRule ? [_rule with { IsPaused = isPaused }] : [] });
        var fake = new FakeWindows();

        new KeepIconsService(config, fake, fake, new FakeLog()).Update();

        Assert.Equal(expected, fake.Command is not null);
        Assert.Equal(expected, fake.IsRunning);
        if (expected)
        {
            Assert.EndsWith("\" --background", fake.Command);
        }
    }

    [Fact]
    public void RegistrationWritesAndRemovesTheRegistryValue()
    {
        // A key of our own, so the real startup list isn't touched.
        var keyPath = $@"Software\IconSwapTests\{Guid.NewGuid():N}";
        try
        {
            var startup = new StartupRegistration(keyPath);
            startup.Unregister(); // must not fail when there is nothing to remove

            startup.Register("command");
            using (var key = Registry.CurrentUser.OpenSubKey(keyPath)!)
            {
                Assert.Equal("command", key.GetValue("IconSwap"));
                startup.UnregisterCommand("another copy of the app");
                Assert.Equal("command", key.GetValue("IconSwap"));
                startup.UnregisterCommand("command");
                Assert.Null(key.GetValue("IconSwap"));

                startup.Register("command");
                startup.Unregister();
                Assert.Null(key.GetValue("IconSwap"));
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\IconSwapTests", throwOnMissingSubKey: false);
        }
    }

    private sealed class FakeWindows : IStartupRegistration, IBackgroundProcess
    {
        public string? Command { get; private set; }

        public bool IsRunning { get; private set; }

        public void Register(string command) => Command = command;

        public void Unregister() => Command = null;

        public void EnsureRunning() => IsRunning = true;
    }
}
