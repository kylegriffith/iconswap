namespace IconSwap.Core.Tests;

public class AppIdentityTests
{
    private const string Brave = @"C:\apps\brave.exe";

    [Theory]
    [InlineData(Brave, "", @"c:\Apps\BRAVE.exe", " ", true)]
    [InlineData(Brave, "", @"C:\other\brave.exe", "", false)]
    // The same browser in different places
    [InlineData(Brave, "--source-shortcut-location=start-menu", Brave, "--source-shortcut-location=desktop", true)]
    [InlineData(Brave, "", Brave, "--source-shortcut-location=desktop", true)]
    // Web apps
    [InlineData(Brave, "", Brave, "--app-id=abc", false)]
    [InlineData(Brave, "--app-id=abc", Brave, "--app-id=xyz", false)]
    [InlineData(Brave, "--app-id=abc", Brave, "--app-id=abc --source-shortcut-location=desktop", true)]
    // Without a target, only the very same shortcut matches; the test uses two different ones.
    [InlineData("", "", "", "", false)]
    public void SameProgramAndArgumentsMeansSameApp(
        string target1, string arguments1, string target2, string arguments2, bool expected)
    {
        var first = new ShortcutInfo(@"C:\1.lnk", target1, arguments1, "", new IconLocation("", 0));
        var second = new ShortcutInfo(@"C:\2.lnk", target2, arguments2, "", new IconLocation("", 0));

        Assert.Equal(expected, AppIdentity.For(first) == AppIdentity.For(second));
        Assert.Equal(expected, new IconRule("1", AppIdentity.For(first), @"C:\a.ico").Matches(second));
        Assert.Equal(AppIdentity.For(first), AppIdentity.For(first with { ShortcutPath = first.ShortcutPath.ToLowerInvariant() }));
    }
}
