namespace IconSwap.Core.Tests;

public class AppPathsTests
{
    [Fact]
    public void AllPathsAreInsideTheRoot()
    {
        var paths = new AppPaths(@"C:\example");

        Assert.Equal(@"C:\example\config.json", paths.ConfigFile);
        Assert.Equal(@"C:\example\icons", paths.IconsFolder);
        Assert.Equal(@"C:\example\logs", paths.LogsFolder);
    }

    [Fact]
    public void ForCurrentUserIsUnderLocalAppData()
    {
        var localAppData = Environment.GetEnvironmentVariable("LOCALAPPDATA");

        Assert.Equal($@"{localAppData}\IconSwap", AppPaths.ForCurrentUser().Root);
    }
}
