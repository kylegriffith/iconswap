using System.Runtime.InteropServices;
using IconSwap.Core.Interop;

namespace IconSwap.Core.Tests.Helpers;

/// <summary>Creates .lnk files for tests and reads the details the app itself doesn't look at.</summary>
internal static class TestShortcut
{
    public const string AppId = "IconSwap.Tests.Example";
    public const string Description = "Example description";
    public const ushort Hotkey = 0x0641; // Ctrl+Alt+A
    public const int Maximized = 3;

    private static readonly PropertyKey _appIdKey = new(new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), 5);

    public static string Target { get; } = Path.Combine(Environment.SystemDirectory, "notepad.exe");

    public static string Create(string path, IconLocation? icon = null, string arguments = "--example \"two words\"")
    {
        var link = ShellLink.Create();
        link.SetPath(Target);
        link.SetArguments(arguments);
        link.SetWorkingDirectory(Environment.SystemDirectory);
        link.SetDescription(Description);
        link.SetHotkey(Hotkey);
        link.SetShowCmd(Maximized);
        if (icon is not null)
        {
            link.SetIconLocation(icon.Path, icon.Index);
        }

        var properties = (IPropertyStore)link;
        var text = Marshal.StringToCoTaskMemUni(AppId);
        try
        {
            properties.SetValue(_appIdKey, new PropertyText { Type = PropertyText.UnicodeText, Text = text });
            properties.Commit();
        }
        finally
        {
            Marshal.FreeCoTaskMem(text);
        }

        ((IPersistFile)link).Save(path, true);
        return path;
    }

    public static unsafe (string? AppId, string Description, ushort Hotkey, int ShowCommand) ReadDetails(string path)
    {
        var link = ShellLink.Create();
        ((IPersistFile)link).Load(path, 0);

        ((IPropertyStore)link).GetValue(_appIdKey, out var appId);
        var appIdText = Marshal.PtrToStringUni(appId.Text);
        Marshal.FreeCoTaskMem(appId.Text);

        var description = new char[1024];
        fixed (char* pointer = description)
        {
            link.GetDescription(pointer, description.Length);
            link.GetHotkey(out var hotkey);
            link.GetShowCmd(out var showCommand);
            return (appIdText, new string(pointer), hotkey, showCommand);
        }
    }
}
