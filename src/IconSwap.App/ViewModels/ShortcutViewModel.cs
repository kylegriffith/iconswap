using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using IconSwap.Core;

namespace IconSwap.App.ViewModels;

/// <summary>One row in the shortcut list.</summary>
/// <remarks>
/// [ObservableProperty] generates code that tells the window when the value changes, so whatever
/// is bound to it in XAML updates by itself.
/// </remarks>
public sealed partial class ShortcutViewModel(ScannedShortcut scanned, AppGroup group) : ObservableObject
{
    public ScannedShortcut Scanned { get; } = scanned;

    /// <summary>Shortcuts with the same identity are changed together.</summary>
    public AppIdentity App { get; } = AppIdentity.For(scanned.Shortcut);

    public string ShortcutPath { get; } = scanned.Shortcut.ShortcutPath;

    public string Name { get; } = scanned.Shortcut.Name;

    public string TargetPath { get; } = scanned.Shortcut.TargetPath;

    public string Location { get; } = scanned.Folder.Label;

    public bool NeedsAdmin { get; } = scanned.Folder.NeedsAdmin;

    public AppGroup Group { get; } = group;

    [ObservableProperty]
    public partial BitmapSource? Image { get; set; }

    /// <summary>True once IconSwap has changed this shortcut.</summary>
    [ObservableProperty]
    public partial bool IsChanged { get; set; }

    public bool Contains(string text) =>
        Name.Contains(text, StringComparison.CurrentCultureIgnoreCase)
        || Group.Name.Contains(text, StringComparison.CurrentCultureIgnoreCase)
        || Path.GetFileName(TargetPath).Contains(text, StringComparison.OrdinalIgnoreCase);
}
