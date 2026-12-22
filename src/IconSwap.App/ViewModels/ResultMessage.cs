using IconSwap.Core;
using Wpf.Ui.Controls;

namespace IconSwap.App.ViewModels;

/// <summary>Puts the outcome of a change into words.</summary>
internal static class ResultMessage
{
    public static (InfoBarSeverity Severity, string Message) Describe(
        string verb, IReadOnlyList<ShortcutViewModel> app, ChangeResult result)
    {
        var sentences = new List<string>();

        if (result.Changed.Count > 0)
        {
            sentences.Add($"{verb} {app[0].Name}: {Locations(result.Changed)}.");
        }

        if (result.NeedsAdmin.Count > 0)
        {
            sentences.Add($"Skipped {Locations(result.NeedsAdmin)}: use “Apply with admin” to change shortcuts shared by all users.");
        }

        if (result.AdminDeclined)
        {
            sentences.Add("The shortcuts shared by all users stay as they were, because the admin prompt was declined.");
        }

        if (result.Failed.Count > 0)
        {
            sentences.Add($"Could not change {Locations(result.Failed)}. {result.Error ?? "The log file may say why."}");
        }

        if (Labels(result.Changed).Contains(ShortcutFolder.TaskbarLabel))
        {
            sentences.Add("If the taskbar still shows the old icon, click Restart Explorer.");
        }

        var severity = result.Failed.Count > 0 ? InfoBarSeverity.Error
            : result.AdminDeclined ? InfoBarSeverity.Warning
            : InfoBarSeverity.Success;
        return (severity, string.Join(" ", sentences));

        // Local functions can use the variables of the method around them.
        string Locations(IReadOnlyList<string> paths) => string.Join(", ", Labels(paths));

        IEnumerable<string> Labels(IReadOnlyList<string> paths) =>
            app.Where(shortcut => paths.Contains(shortcut.ShortcutPath)).Select(shortcut => shortcut.Location).Distinct();
    }
}
