using System.Windows;
using IconSwap.Core;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace IconSwap.App.Services;

/// <summary>Switches between light and dark, and chooses the see-through window background.</summary>
public sealed class ThemeService
{
    private Window? _window;
    private bool _isFollowingSystem;

    /// <summary>
    /// Acrylic is frosted glass that shows what is behind the window. Mica, the fallback, only
    /// picks up the wallpaper's colors.
    /// </summary>
    public static WindowBackdropType Backdrop { get; } =
        WindowBackdrop.IsSupported(WindowBackdropType.Acrylic) ? WindowBackdropType.Acrylic : WindowBackdropType.Mica;

    /// <summary>Call once, when the main window has loaded.</summary>
    public void Attach(Window window, AppTheme theme)
    {
        _window = window;
        Apply(theme);
    }

    public void Apply(AppTheme theme)
    {
        if (_window is null)
        {
            return;
        }

        var followSystem = theme == AppTheme.System;
        if (!followSystem && _isFollowingSystem)
        {
            SystemThemeWatcher.UnWatch(_window);
        }

        if (followSystem)
        {
            ApplicationThemeManager.ApplySystemTheme();
        }

        // Always pass the backdrop: without it, WPF-UI switches the window back to Mica.
        ApplicationThemeManager.Apply(
            theme switch
            {
                AppTheme.Light => ApplicationTheme.Light,
                AppTheme.Dark => ApplicationTheme.Dark,
                _ => ApplicationThemeManager.GetAppTheme(),
            },
            Backdrop);

        if (followSystem && !_isFollowingSystem)
        {
            SystemThemeWatcher.Watch(_window, Backdrop);
        }

        _isFollowingSystem = followSystem;
    }
}
