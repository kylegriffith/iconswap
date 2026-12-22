namespace IconSwap.Core.Tests.Helpers;

/// <summary>A new empty folder that is deleted when the test ends ("using" calls Dispose).</summary>
public sealed class TempFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("IconSwapTests-").FullName;

    public string File(string name) => System.IO.Path.Combine(Path, name);

    public void Dispose() => Directory.Delete(Path, recursive: true);
}
