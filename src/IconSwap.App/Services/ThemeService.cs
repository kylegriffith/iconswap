using System.Windows;
using IconSwap.Core;
using Wpf.Ui.Appearance;

namespace IconSwap.App.Services;

/// <summary>Switches between light and dark.</summary>
public sealed class ThemeService
{
    private Window? _window;
    private bool _isFollowingSystem;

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
        if (followSystem && !_isFollowingSystem)
        {
            SystemThemeWatcher.Watch(_window);
        }
        else if (!followSystem && _isFollowingSystem)
        {
            SystemThemeWatcher.UnWatch(_window);
        }

        _isFollowingSystem = followSystem;

        if (followSystem)
        {
            ApplicationThemeManager.ApplySystemTheme();
        }
        else
        {
            ApplicationThemeManager.Apply(theme == AppTheme.Dark ? ApplicationTheme.Dark : ApplicationTheme.Light);
        }
    }
}
