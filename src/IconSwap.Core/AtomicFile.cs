namespace IconSwap.Core;

/// <summary>Writes a file so that a crash halfway never leaves a half-written one behind.</summary>
internal static class AtomicFile
{
    public static void Write(string path, byte[] content)
    {
        var temporary = path + ".tmp";
        File.WriteAllBytes(temporary, content);
        File.Move(temporary, path, overwrite: true);
    }
}
