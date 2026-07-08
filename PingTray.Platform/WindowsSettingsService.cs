using System.Text.Json;
using System.Text.Json.Serialization;
using PingTray.Core.Abstractions;
using PingTray.Core.Localization;
using PingTray.Core.Models;

namespace PingTray.Platform;

/// <summary>
/// Persists <see cref="AppSettings"/> as JSON under %APPDATA%\PingTray\settings.json.
/// Replaces the macOS UserDefaults store.
/// </summary>
public sealed class WindowsSettingsService : ISettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new AppLanguageJsonConverter(), new JsonStringEnumConverter() }
    };

    private readonly string _filePath;
    private readonly object _gate = new();
    private AppSettings? _cache;

    public WindowsSettingsService(string? filePath = null)
    {
        if (filePath is not null)
        {
            _filePath = filePath;
        }
        else
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "PingTray");
            _filePath = Path.Combine(dir, "settings.json");
        }
    }

    public AppSettings Load()
    {
        lock (_gate)
        {
            _cache ??= ReadFromDisk();
            return _cache.Clone();
        }
    }

    public void Save(AppSettings settings)
    {
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(settings, JsonOptions);

        lock (_gate)
        {
            File.WriteAllText(_filePath, json);
            _cache = settings.Clone();
        }
    }

    private AppSettings ReadFromDisk()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                var json = File.ReadAllText(_filePath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (settings is not null)
                {
                    return settings;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // Corrupt or unreadable file -> fall back to defaults.
        }

        return new AppSettings();
    }

    private sealed class AppLanguageJsonConverter : JsonConverter<AppLanguage>
    {
        public override AppLanguage Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String &&
                Enum.TryParse<AppLanguage>(reader.GetString(), ignoreCase: true, out var parsed))
            {
                return LocalizationService.Normalize(parsed);
            }

            if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var numeric))
            {
                return LocalizationService.Normalize((AppLanguage)numeric);
            }

            using var ignored = JsonDocument.ParseValue(ref reader);
            return AppLanguage.Auto;
        }

        public override void Write(
            Utf8JsonWriter writer,
            AppLanguage value,
            JsonSerializerOptions options) =>
            writer.WriteStringValue(LocalizationService.Normalize(value).ToString());
    }
}
