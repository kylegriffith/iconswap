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
        var rule = new IconRule("1", new AppIdentity(@"C:\BRAVE.EXE", "--app-id=abc", ""), @"C:\brave.ico");
        var original = new OriginalIcon(@"C:\Brave.lnk", new IconLocation("", 0));

        store.Save(new AppConfig { Rules = [rule], OriginalIcons = [original] });

        Assert.Equal([rule], store.Load().Rules);
        Assert.Equal([original], store.Load().OriginalIcons);
    }

    [Fact]
    public void SettingsAreSavedWithoutTouchingTheRest()
    {
        using var temp = new TempFolder();
        var store = new ConfigStore(temp.File("config.json"));
        store.Save(new AppConfig { OriginalIcons = [new(@"C:\a.lnk", new IconLocation("", 0))] });

        store.Update(config => config with { Theme = AppTheme.Dark, CustomIconFolders = [@"C:\logos"] });

        var loaded = store.Load();
        Assert.Equal(AppTheme.Dark, loaded.Theme);
        Assert.Equal([@"C:\logos"], loaded.CustomIconFolders);
        Assert.Single(loaded.OriginalIcons);
        Assert.Contains("\"Dark\"", File.ReadAllText(temp.File("config.json")));
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("null")]
    [InlineData("""{ "theme": "Purple" }""")]
    [InlineData("""{ "originalIcons": [{ "shortcutPath": "C:\\a.lnk" }] }""")]
    public void DamagedFileIsReportedInsteadOfReplaced(string content)
    {
        using var temp = new TempFolder();
        File.WriteAllText(temp.File("config.json"), content);

        Assert.Throws<InvalidDataException>(() => new ConfigStore(temp.File("config.json")).Load());
    }
}
