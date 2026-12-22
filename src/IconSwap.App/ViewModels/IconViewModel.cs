using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using IconSwap.Core;

namespace IconSwap.App.ViewModels;

/// <summary>One picture in the icon picker.</summary>
public sealed partial class IconViewModel(IconFile file) : ObservableObject
{
    public string Path { get; } = file.Path;

    public string Name { get; } = file.Name;

    [ObservableProperty]
    public partial BitmapSource? Thumbnail { get; set; }
}
