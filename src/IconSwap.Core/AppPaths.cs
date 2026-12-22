namespace IconSwap.Core;

/// <summary>
/// Where IconSwap keeps its own files. Pass a temp folder as <paramref name="root"/> in tests
/// so they never touch the real user profile.
/// </summary>
/// <remarks>
/// The parentheses after the class name are a "primary constructor": like Python's
/// <c>__init__(self, root)</c>, with <c>root</c> available throughout the class.
/// </remarks>
public sealed class AppPaths(string root)
{
    public string Root { get; } = root;

    public string ConfigFile => Path.Combine(Root, "config.json");

    public string IconsFolder => Path.Combine(Root, "icons");

    public string LogsFolder => Path.Combine(Root, "logs");

    /// <summary>The real location: <c>%LocalAppData%\IconSwap</c>.</summary>
    public static AppPaths ForCurrentUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "IconSwap"));
}
