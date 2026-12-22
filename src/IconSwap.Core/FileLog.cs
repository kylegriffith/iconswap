using System.Globalization;

namespace IconSwap.Core;

/// <summary>Writes one log file per day and keeps the most recent ones.</summary>
public sealed class FileLog(string folder, TimeProvider clock) : IAppLog
{
    public const int FilesToKeep = 14;

    private readonly Lock _lock = new();

    public void Write(string message)
    {
        var now = clock.GetLocalNow();
        var file = Path.Combine(folder, string.Create(CultureInfo.InvariantCulture, $"iconswap-{now:yyyy-MM-dd}.log"));
        var line = string.Create(CultureInfo.InvariantCulture, $"{now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}");

        // Only one thread at a time may run this block.
        lock (_lock)
        {
            Directory.CreateDirectory(folder);
            var isNewFile = !File.Exists(file);
            File.AppendAllText(file, line);

            if (isNewFile)
            {
                DeleteOldFiles();
            }
        }
    }

    private void DeleteOldFiles()
    {
        // The date format sorts alphabetically, so the newest files come first here.
        foreach (var old in Directory.GetFiles(folder, "iconswap-*.log").OrderDescending().Skip(FilesToKeep))
        {
            File.Delete(old);
        }
    }
}
