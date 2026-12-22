namespace IconSwap.Core;

/// <summary>
/// Where a shortcut's icon comes from: a file and which icon inside it. An empty path means
/// "use the target's own icon".
/// </summary>
/// <remarks>
/// A "record" is like a frozen Python dataclass: immutable, and compared by value.
/// </remarks>
public sealed record IconLocation(string Path, int Index)
{
    public override string ToString() => Path.Length == 0 ? "(target's own icon)" : $"{Path},{Index}";
}
