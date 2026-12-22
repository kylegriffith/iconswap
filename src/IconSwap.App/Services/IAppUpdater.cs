namespace IconSwap.App.Services;

/// <summary>Finds and installs new versions of IconSwap.</summary>
public interface IAppUpdater
{
    /// <summary>False when started from a build folder, where there is nothing to update.</summary>
    bool IsInstalled { get; }

    string CurrentVersion { get; }

    /// <summary>Returns the newest version, or null if this is already it.</summary>
    /// <exception cref="UpdateFailedException" />
    Task<string?> CheckAsync();

    /// <summary>Downloads the version found by <see cref="CheckAsync"/> and reports the progress in percent.</summary>
    /// <exception cref="UpdateFailedException" />
    Task DownloadAsync(Action<int> reportProgress);

    /// <summary>Closes the app, installs the downloaded version and starts it.</summary>
    /// <exception cref="UpdateFailedException" />
    void InstallAndRestart();
}
