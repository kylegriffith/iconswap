namespace IconSwap.Core;

/// <summary>What happened to each shortcut of an app. The lists contain shortcut paths.</summary>
public sealed record ChangeResult(
    IReadOnlyList<string> Changed,
    IReadOnlyList<string> NeedsAdmin,
    IReadOnlyList<string> Failed)
{
    /// <summary>True if the user answered No to the Windows admin prompt.</summary>
    public bool AdminDeclined { get; init; }

    /// <summary>The reason for the first failure, if known.</summary>
    public string? Error { get; init; }
}
