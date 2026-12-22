namespace IconSwap.Core.Tests;

public class IconRuleTests
{
    [Theory]
    [InlineData(@"C:\apps\brave.exe", "", @"c:\Apps\BRAVE.exe", " ", true)]
    [InlineData(@"C:\apps\brave.exe", "", @"C:\other\brave.exe", "", false)]
    [InlineData(@"C:\apps\brave.exe", "", @"C:\apps\brave.exe", "--app-id=abc", false)] // a web app
    [InlineData(@"C:\apps\brave.exe", "--app-id=abc", @"C:\apps\brave.exe", "--app-id=abc", true)]
    [InlineData(@"C:\apps\brave.exe", "--app-id=abc", @"C:\apps\brave.exe", "--app-id=xyz", false)]
    [InlineData("", "", "", "", false)] // shortcuts without a file target must never match
    public void MatchesByProgramAndArguments(
        string ruleTarget, string ruleArguments, string target, string arguments, bool expected)
    {
        var shortcut = new ShortcutInfo(@"C:\a.lnk", target, arguments, "", new IconLocation("", 0));

        Assert.Equal(expected, new IconRule("1", ruleTarget, ruleArguments, @"C:\a.ico").Matches(shortcut));
    }
}
