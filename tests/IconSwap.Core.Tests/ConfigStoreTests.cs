using IconSwap.Core.Tests.Helpers;

namespace IconSwap.Core.Tests;

public class ConfigStoreTests
{
    [Fact]
    public void MissingFileGivesAnEmptyConfig()
    {
        using var temp = new TempFolder();

        var config = new ConfigStore(temp.File("config.json")).Load();

        Assert.Empty(config.Rules);
        Assert.Empty(config.OriginalIcons);
    }

    [Fact]
    public void SavedConfigLoadsBack()
    {
        using var temp = new TempFolder();
        var store = new ConfigStore(Path.Combine(temp.Path, "new folder", "config.json"));
        var rule = new IconRule("1", @"C:\brave.exe", "--app-id=abc", @"C:\brave.ico");
        var original = new OriginalIcon(@"C:\Brave.lnk", new IconLocation("", 0));

        store.Save(new AppConfig { Rules = [rule], OriginalIcons = [original] });

        Assert.Equal([rule], store.Load().Rules);
        Assert.Equal([original], store.Load().OriginalIcons);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("null")]
    [InlineData("""{ "originalIcons": [{ "shortcutPath": "C:\\a.lnk" }] }""")]
    public void DamagedFileIsReportedInsteadOfReplaced(string content)
    {
        using var temp = new TempFolder();
        File.WriteAllText(temp.File("config.json"), content);

        Assert.Throws<InvalidDataException>(() => new ConfigStore(temp.File("config.json")).Load());
    }
}
