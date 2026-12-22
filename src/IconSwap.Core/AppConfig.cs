namespace IconSwap.Core;

/// <summary>Everything saved in config.json.</summary>
public sealed record AppConfig
{
    public AppTheme Theme { get; init; } = AppTheme.System;

    /// <summary>The "Glass darkness" slider. Null means the default from App.xaml.</summary>
    public double? GlassDarkness { get; init; }

    public IReadOnlyList<string> CustomIconFolders { get; init; } = [];

    public IReadOnlyList<IconRule> Rules { get; init; } = [];

    public IReadOnlyList<OriginalIcon> OriginalIcons { get; init; } = [];
}
