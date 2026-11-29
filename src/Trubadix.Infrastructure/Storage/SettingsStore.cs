using System.Text.Json;
using System.Text.Json.Serialization;

namespace Trubadix.Infrastructure.Storage;

public sealed partial class SettingsStore(string dataDirectory)
{
    public string Folder => dataDirectory;

    private string FilePath => Path.Combine(dataDirectory, "settings.json");

    public AppSettings Load()
    {
        try
        {
            return File.Exists(this.FilePath)
                ? JsonSerializer.Deserialize(File.ReadAllText(this.FilePath), SettingsJson.Default.AppSettings) ?? new AppSettings()
                : new AppSettings();
        }
        catch (JsonException)
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(dataDirectory);
        AtomicFile.Write(this.FilePath, JsonSerializer.SerializeToUtf8Bytes(settings, SettingsJson.Default.AppSettings));
    }

    [JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
    [JsonSerializable(typeof(AppSettings))]
    private sealed partial class SettingsJson : JsonSerializerContext;
}
