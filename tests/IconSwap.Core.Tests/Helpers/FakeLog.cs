namespace IconSwap.Core.Tests.Helpers;

internal sealed class FakeLog : IAppLog
{
    public List<string> Messages { get; } = [];

    public void Write(string message) => Messages.Add(message);
}
