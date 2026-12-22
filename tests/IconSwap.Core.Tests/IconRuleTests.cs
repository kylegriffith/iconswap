namespace IconSwap.Core.Tests;

public class IconRuleTests
{
    [Theory]
    [InlineData(@"C:\apps\brave.exe", @"c:\Apps\BRAVE.exe", true)]
    [InlineData(@"C:\apps\brave.exe", @"C:\other\brave.exe", false)]
    [InlineData("", "", false)] // shortcuts without a file target must never match
    public void MatchesByTarget(string ruleTarget, string shortcutTarget, bool expected)
    {
        var shortcut = new ShortcutInfo(@"C:\a.lnk", shortcutTarget, "", "", new IconLocation("", 0));

        Assert.Equal(expected, new IconRule("1", ruleTarget, @"C:\a.ico").Matches(shortcut));
    }
}
