using System.Windows;
using System.Windows.Forms;
using Application = System.Windows.Application;

namespace IconSwap.App.Services;

/// <summary>The icon next to the clock while the background process runs.</summary>
public sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon _icon;

    public TrayIcon(Action open, Action exit)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Open IconSwap", null, (_, _) => open());
        menu.Items.Add("Exit", null, (_, _) => exit());

        var file = Application.GetResourceStream(
            new Uri("/IconSwap;component/Assets/IconSwap.ico", UriKind.Relative));
        using (file.Stream)
        {
            _icon = new NotifyIcon
            {
                Icon = new System.Drawing.Icon(file.Stream, SystemInformation.SmallIconSize),
                Text = "IconSwap keeps your icons applied",
                ContextMenuStrip = menu,
                Visible = true,
            };
        }

        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                open();
            }
        };
    }

    // Without this, the icon would stay visible until the mouse moves over it.
    public void Dispose()
    {
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Icon?.Dispose();
        _icon.Dispose();
    }
}
