using PingTray.Core.Models;

namespace PingTray.Core.Abstractions;

/// <summary>
/// Persists and loads <see cref="AppSettings"/>. The macOS app used UserDefaults;
/// the Windows implementation uses a JSON file under %APPDATA%.
/// </summary>
public interface ISettingsService
{
    /// <summary>Loads settings, falling back to defaults for missing values.</summary>
    AppSettings Load();

    /// <summary>Persists the supplied settings.</summary>
    void Save(AppSettings settings);
}
