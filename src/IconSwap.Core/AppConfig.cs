namespace IconSwap.Core;

/// <summary>Everything saved in config.json.</summary>
public sealed record AppConfig
{
    public IReadOnlyList<IconRule> Rules { get; init; } = [];

    public IReadOnlyList<OriginalIcon> OriginalIcons { get; init; } = [];
}
