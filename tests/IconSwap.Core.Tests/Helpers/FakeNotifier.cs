namespace IconSwap.Core.Tests.Helpers;

internal sealed class FakeNotifier : IShellNotifier
{
    public List<string> Changed { get; } = [];

    public void ShortcutChanged(string shortcutPath) => Changed.Add(shortcutPath);
}
