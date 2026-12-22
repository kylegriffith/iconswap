namespace IconSwap.App.Services;

/// <summary>Windows that ask the user something. View models use this instead of opening windows themselves.</summary>
public interface IDialogs
{
    /// <summary>Returns null if the user cancels.</summary>
    string? PickImage();

    /// <summary>Returns null if the user cancels.</summary>
    string? PickFolder();

    Task<bool> ConfirmAsync(string title, string message, string confirmButton);

    void OpenFolder(string path);
}
