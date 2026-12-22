using System.Reflection;
using Velopack;
using Velopack.Sources;

namespace IconSwap.App.Services;

/// <summary>Gets updates from the project's GitHub releases.</summary>
public sealed class VelopackUpdater(IUpdateSource source) : IAppUpdater
{
    public const string RepositoryUrl = "https://github.com/kylegriffith/iconswap";

    private readonly UpdateManager _manager = new(source);
    private UpdateInfo? _update;

    public bool IsInstalled => _manager.IsInstalled;

    public string CurrentVersion { get; } =
        typeof(VelopackUpdater).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;

    public async Task<string?> CheckAsync()
    {
        try
        {
            _update = await _manager.CheckForUpdatesAsync();
            return _update?.TargetFullRelease.Version.ToString();
        }
        catch (Exception e)
        {
            // Velopack and the network can fail in many ways, and all mean the same to the user.
            throw new UpdateFailedException(e);
        }
    }

    public async Task DownloadAsync(Action<int> reportProgress)
    {
        try
        {
            await _manager.DownloadUpdatesAsync(_update!, reportProgress);
        }
        catch (Exception e)
        {
            throw new UpdateFailedException(e);
        }
    }

    public void InstallAndRestart()
    {
        try
        {
            _manager.ApplyUpdatesAndRestart(_update!.TargetFullRelease);
        }
        catch (Exception e)
        {
            throw new UpdateFailedException(e);
        }
    }
}
