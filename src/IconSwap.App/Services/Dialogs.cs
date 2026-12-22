using System.Diagnostics;
using Microsoft.Win32;
using MessageBox = Wpf.Ui.Controls.MessageBox;
using MessageBoxResult = Wpf.Ui.Controls.MessageBoxResult;

namespace IconSwap.App.Services;

public sealed class Dialogs : IDialogs
{
    public string? PickImage()
    {
        var dialog = new OpenFileDialog { Title = "Choose an image", Filter = "Images (*.png;*.ico)|*.png;*.ico" };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickFolder()
    {
        var dialog = new OpenFolderDialog { Title = "Choose a folder with images" };
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    public async Task<bool> ConfirmAsync(string title, string message, string confirmButton)
    {
        var box = new MessageBox
        {
            Title = title,
            Content = message,
            PrimaryButtonText = confirmButton,
            CloseButtonText = "Cancel",
        };
        return await box.ShowDialogAsync() == MessageBoxResult.Primary;
    }

    public void OpenFolder(string path)
    {
        Directory.CreateDirectory(path);
        // UseShellExecute opens the folder the same way as double-clicking it.
        using var process = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
