namespace IconSwap.Core;

/// <summary>Restarts Windows Explorer, which makes the taskbar load its icons again.</summary>
public interface IExplorerRestarter
{
    Task RestartAsync();
}
