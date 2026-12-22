using System.Text.Json;

namespace IconSwap.Core;

/// <summary>Loads and saves <see cref="AppConfig"/> as JSON.</summary>
public sealed class ConfigStore(string file)
{
    private static readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        // Fail on missing or null values instead of handing out half-filled objects.
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    public AppConfig Load()
    {
        if (!File.Exists(file))
        {
            return new AppConfig();
        }

        try
        {
            return JsonSerializer.Deserialize<AppConfig>(File.ReadAllBytes(file), _options)
                ?? throw new JsonException("The file contains only 'null'.");
        }
        catch (JsonException e)
        {
            // Don't fall back to an empty config: the next save would erase the original-icon backups.
            throw new InvalidDataException($"The config file is damaged: {file}. {e.Message}", e);
        }
    }

    public void Save(AppConfig config)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        AtomicFile.Write(file, JsonSerializer.SerializeToUtf8Bytes(config, _options));
    }
}
