namespace IconSwap.Core;

/// <summary>An image the user can choose as an icon.</summary>
public sealed record IconFile(string Path)
{
    public string Name => System.IO.Path.GetFileNameWithoutExtension(Path);
}
