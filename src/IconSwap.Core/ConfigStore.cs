using System.Text.Json;
using System.Text.Json.Serialization;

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
        // Save enums as readable names instead of numbers.
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly CrossProcessLock _lock = new(file);

    public AppConfig Load() => _lock.Run(() =>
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
    });

    /// <summary>Loads the config, changes it and saves it, without anyone else getting in between.</summary>
    public void Update(Func<AppConfig, AppConfig> change) => _lock.Run(() => Save(change(Load())));

    public void Save(AppConfig config) => _lock.Run(() =>
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        AtomicFile.Write(file, JsonSerializer.SerializeToUtf8Bytes(config, _options));
    });
}
