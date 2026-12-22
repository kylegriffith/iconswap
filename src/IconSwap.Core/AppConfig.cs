using System.Text.Json.Serialization;

namespace IconSwap.Core;

/// <summary>Everything saved in config.json.</summary>
public sealed record AppConfig
{
    public AppTheme Theme { get; init; } = AppTheme.System;

    /// <summary>The "Glass darkness" slider. Null means the default from App.xaml.</summary>
    public double? GlassDarkness { get; init; }

    public IReadOnlyList<string> CustomIconFolders { get; init; } = [];

    /// <summary>The "Keep icons applied" switch.</summary>
    public bool KeepIconsApplied { get; init; } = true;

    public IReadOnlyList<IconRule> Rules { get; init; } = [];

    public IReadOnlyList<OriginalIcon> OriginalIcons { get; init; } = [];

    /// <summary>True if the background process has something to do.</summary>
    [JsonIgnore]
    public bool NeedsBackground => KeepIconsApplied && Rules.Any(rule => !rule.IsPaused);
}
