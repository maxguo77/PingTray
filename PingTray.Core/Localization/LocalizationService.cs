using System.Globalization;
using PingTray.Core.Models;

namespace PingTray.Core.Localization;

/// <summary>
/// Resolves the persisted language preference to one of PingTray's supported
/// resource cultures. The effective culture is app-local so changing it is
/// immediate and does not mutate the process or operating-system culture.
/// </summary>
public static class LocalizationService
{
    private static readonly object Gate = new();
    private static AppLanguage _selectedLanguage = AppLanguage.English;
    private static CultureInfo _effectiveCulture = CultureInfo.GetCultureInfo("en");

    public static AppLanguage SelectedLanguage
    {
        get { lock (Gate) { return _selectedLanguage; } }
    }

    public static CultureInfo EffectiveCulture
    {
        get { lock (Gate) { return _effectiveCulture; } }
    }

    public static AppLanguage Normalize(AppLanguage language) =>
        Enum.IsDefined(language) ? language : AppLanguage.Auto;

    public static CultureInfo ResolveCulture(AppLanguage language, CultureInfo systemUiCulture)
    {
        ArgumentNullException.ThrowIfNull(systemUiCulture);
        language = Normalize(language);

        return language switch
        {
            AppLanguage.English => CultureInfo.GetCultureInfo("en"),
            AppLanguage.SimplifiedChinese => CultureInfo.GetCultureInfo("zh-CN"),
            _ when IsSimplifiedChinese(systemUiCulture) => CultureInfo.GetCultureInfo("zh-CN"),
            _ => CultureInfo.GetCultureInfo("en")
        };
    }

    public static void Apply(AppLanguage language, CultureInfo? systemUiCulture = null)
    {
        language = Normalize(language);
        var culture = ResolveCulture(language, systemUiCulture ?? CultureInfo.CurrentUICulture);

        lock (Gate)
        {
            _selectedLanguage = language;
            _effectiveCulture = culture;
        }
    }

    private static bool IsSimplifiedChinese(CultureInfo culture)
    {
        var name = culture.Name;
        return name.Equals("zh-CN", StringComparison.OrdinalIgnoreCase) ||
               name.Equals("zh-SG", StringComparison.OrdinalIgnoreCase) ||
               name.Equals("zh-Hans", StringComparison.OrdinalIgnoreCase) ||
               name.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase);
    }
}
