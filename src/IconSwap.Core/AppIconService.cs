using System.Runtime.InteropServices;

namespace IconSwap.Core;

/// <summary>
/// Changes and restores all shortcuts of one app together, and keeps the app's
/// <see cref="IconRule"/> up to date.
/// </summary>
/// <remarks>Every method expects the shortcuts of a single app (see <see cref="AppIdentity"/>).</remarks>
public sealed class AppIconService(
    IconService shortcuts,
    IShortcutEditor editor,
    IShellNotifier notifier,
    IconStore icons,
    ConfigStore configStore,
    IElevatedRunner elevated)
{
    /// <summary>Changes the user's own shortcuts and reports the ones that need an administrator.</summary>
    public ChangeResult Apply(IReadOnlyList<ScannedShortcut> app, string imagePath)
    {
        var identity = AppIdentity.For(app[0].Shortcut);
        var previousRule = FindRule(identity);
        var icon = new IconLocation(icons.Import(imagePath), 0);
        SaveRule(identity, icon.Path);

        var result = ChangeEach(OwnPaths(app), path => shortcuts.SetStoredIcon(path, icon));
        if (result.Changed.Count == 0)
        {
            ReplaceRule(identity, previousRule);
        }

        return result with { NeedsAdmin = AdminPaths(app) };
    }

    /// <summary>
    /// Changes all of the app's shortcuts after a Windows admin prompt. If the user declines, nothing changes.
    /// </summary>
    public async Task<ChangeResult> ApplyWithAdminAsync(IReadOnlyList<ScannedShortcut> app, string imagePath)
    {
        var identity = AppIdentity.For(app[0].Shortcut);
        var previousRule = FindRule(identity);
        var icon = new IconLocation(icons.Import(imagePath), 0);
        // Paused, so the background process doesn't act on it while the prompt is still open.
        var rule = SaveRule(identity, icon.Path, isPaused: true);

        // The elevated copy only edits shortcuts, so the backups are made here, before it runs.
        var paths = AdminPaths(app);
        var newBackups = paths.Where(shortcuts.BackUp).ToList();
        IReadOnlyList<string> changed = [];
        try
        {
            var accepted = await elevated.RunAsync(ElevatedChanges.ApplyMode, rule.Id);
            changed = accepted ? [.. paths.Where(path => HasIcon(path, icon))] : [];
            var result = AdminResult(paths, changed, accepted);
            if (changed.Count == 0)
            {
                return result;
            }

            SaveRule(identity, icon.Path);
            var own = ChangeEach(OwnPaths(app), path => shortcuts.SetStoredIcon(path, icon));
            return Combine(result, own);
        }
        finally
        {
            // Also runs if something above failed: forget whatever didn't happen.
            foreach (var path in newBackups.Except(changed))
            {
                shortcuts.RemoveBackup(path);
            }

            if (changed.Count == 0)
            {
                ReplaceRule(identity, previousRule);
            }
        }
    }

    /// <summary>
    /// Restores every changed shortcut of the app. Shows a Windows admin prompt only if an
    /// all-users shortcut was changed.
    /// </summary>
    public async Task<ChangeResult> RestoreAsync(IReadOnlyList<ScannedShortcut> app)
    {
        var identity = AppIdentity.For(app[0].Shortcut);
        var changedBefore = shortcuts.GetChangedShortcuts();

        // From here on the background process must leave this app alone.
        PauseRule(identity);

        var result = ChangeEach(OwnPaths(app).Where(changedBefore.Contains), path => shortcuts.Restore(path));

        IReadOnlyList<string> adminPaths = [.. AdminPaths(app).Where(changedBefore.Contains)];
        if (adminPaths.Count > 0)
        {
            result = Combine(result, await RestoreWithAdminAsync(identity, adminPaths));
        }

        var stillChanged = shortcuts.GetChangedShortcuts();
        if (!app.Any(found => stillChanged.Contains(found.Shortcut.ShortcutPath)))
        {
            ReplaceRule(identity, null);
        }

        return result;
    }

    private async Task<ChangeResult> RestoreWithAdminAsync(AppIdentity identity, IReadOnlyList<string> paths)
    {
        var config = configStore.Load();
        var rule = FindRule(identity) ?? SaveRule(identity, editor.Read(paths[0]).Icon.Path, isPaused: true);

        var accepted = await elevated.RunAsync(ElevatedChanges.RestoreMode, rule.Id);
        IReadOnlyList<string> restored = accepted
            ? [.. paths.Where(path => HasIcon(path, IconService.FindOriginal(config, path)!.Icon))]
            : [];
        foreach (var path in restored)
        {
            shortcuts.RemoveBackup(path);
        }

        return AdminResult(paths, restored, accepted);
    }

    private ChangeResult AdminResult(IReadOnlyList<string> paths, IReadOnlyList<string> changed, bool accepted)
    {
        // The elevated copy already told Windows, but it may run as a different user.
        foreach (var path in changed)
        {
            notifier.ShortcutChanged(path);
        }

        return new ChangeResult(changed, [], accepted ? [.. paths.Except(changed)] : []) { AdminDeclined = !accepted };
    }

    /// <summary>Runs the change for each path. One failure doesn't stop the others.</summary>
    private static ChangeResult ChangeEach(IEnumerable<string> paths, Action<string> change)
    {
        List<string> changed = [];
        List<string> failed = [];
        string? error = null;

        foreach (var path in paths)
        {
            try
            {
                change(path);
                changed.Add(path);
            }
            catch (Exception e) when (e is COMException or IOException or UnauthorizedAccessException)
            {
                failed.Add(path);
                error ??= e.Message;
            }
        }

        return new ChangeResult(changed, [], failed) { Error = error };
    }

    private bool HasIcon(string shortcutPath, IconLocation icon)
    {
        try
        {
            return editor.Read(shortcutPath).Icon == icon;
        }
        catch (Exception e) when (e is COMException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private IconRule? FindRule(AppIdentity identity) =>
        configStore.Load().Rules.FirstOrDefault(rule => rule.App == identity);

    private IconRule SaveRule(AppIdentity identity, string iconPath, bool isPaused = false)
    {
        var rule = new IconRule(FindRule(identity)?.Id ?? Guid.NewGuid().ToString("N"), identity, iconPath) { IsPaused = isPaused };
        ReplaceRule(identity, rule);
        return rule;
    }

    private void PauseRule(AppIdentity identity)
    {
        if (FindRule(identity) is { } rule)
        {
            ReplaceRule(identity, rule with { IsPaused = true });
        }
    }

    private static ChangeResult Combine(ChangeResult first, ChangeResult second) => new(
        [.. first.Changed, .. second.Changed],
        [.. first.NeedsAdmin, .. second.NeedsAdmin],
        [.. first.Failed, .. second.Failed])
    {
        AdminDeclined = first.AdminDeclined || second.AdminDeclined,
        Error = first.Error ?? second.Error,
    };

    /// <summary>Stores the app's rule, or removes it if <paramref name="rule"/> is null.</summary>
    private void ReplaceRule(AppIdentity identity, IconRule? rule) =>
        configStore.Update(config =>
        {
            var others = config.Rules.Where(existing => existing.App != identity);
            return config with { Rules = rule is null ? [.. others] : [.. others, rule] };
        });

    private static IReadOnlyList<string> OwnPaths(IEnumerable<ScannedShortcut> app) =>
        [.. app.Where(found => !found.Folder.NeedsAdmin).Select(found => found.Shortcut.ShortcutPath)];

    private static IReadOnlyList<string> AdminPaths(IEnumerable<ScannedShortcut> app) =>
        [.. app.Where(found => found.Folder.NeedsAdmin).Select(found => found.Shortcut.ShortcutPath)];
}
