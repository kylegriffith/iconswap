namespace IconSwap.Core;

/// <summary>Starts a program when the user signs in to Windows.</summary>
public interface IStartupRegistration
{
    void Register(string command);

    void Unregister();
}
