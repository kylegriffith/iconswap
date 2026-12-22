namespace IconSwap.Core;

/// <summary>
/// What we read from a .lnk file. <paramref name="TargetPath"/> is empty for shortcuts to things
/// that aren't files, such as File Explorer or Store apps.
/// </summary>
public sealed record ShortcutInfo(
    string ShortcutPath,
    string TargetPath,
    string Arguments,
    string WorkingDirectory,
    IconLocation Icon)
{
    public string Name => Path.GetFileNameWithoutExtension(ShortcutPath);
}
