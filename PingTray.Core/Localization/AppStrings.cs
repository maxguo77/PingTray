using System.Globalization;
using System.Resources;

namespace PingTray.Core.Localization;

/// <summary>Strongly-named access to PingTray's embedded string resources.</summary>
public static class AppStrings
{
    private static readonly ResourceManager Resources = new(
        "PingTray.Core.Resources.Strings",
        typeof(AppStrings).Assembly);

    public static string Get(string key) => Get(key, LocalizationService.EffectiveCulture);

    public static string Get(string key, CultureInfo culture) =>
        Resources.GetString(key, culture) ??
        Resources.GetString(key, CultureInfo.GetCultureInfo("en")) ??
        key;

    public static string Format(string key, params object?[] arguments)
    {
        var culture = LocalizationService.EffectiveCulture;
        return string.Format(culture, Get(key, culture), arguments);
    }

    public static string Checking => Get(nameof(Checking));
    public static string CaptivePortal => Get(nameof(CaptivePortal));
    public static string CaptivePortalDetected => Get(nameof(CaptivePortalDetected));
    public static string Unavailable => Get(nameof(Unavailable));
    public static string Collecting => Get(nameof(Collecting));
    public static string FailedChangeDnsTitle => Get(nameof(FailedChangeDnsTitle));
    public static string NoActiveNetworkInterface => Get(nameof(NoActiveNetworkInterface));
    public static string PreferencesWindowTitle => Get(nameof(PreferencesWindowTitle));
    public static string PreferencesHeading => Get(nameof(PreferencesHeading));
    public static string PingSettings => Get(nameof(PingSettings));
    public static string PingIntervalLabel => Get(nameof(PingIntervalLabel));
    public static string TargetHostLabel => Get(nameof(TargetHostLabel));
    public static string HighPingThresholdLabel => Get(nameof(HighPingThresholdLabel));
    public static string CustomDnsLabel => Get(nameof(CustomDnsLabel));
    public static string PacketLoss => Get(nameof(PacketLoss));
    public static string ActiveProbingModeLabel => Get(nameof(ActiveProbingModeLabel));
    public static string PeriodicConcurrentBursts => Get(nameof(PeriodicConcurrentBursts));
    public static string ActiveProbeIntervalLabel => Get(nameof(ActiveProbeIntervalLabel));
    public static string ActiveBurstSizeLabel => Get(nameof(ActiveBurstSizeLabel));
    public static string LossWindowSizeLabel => Get(nameof(LossWindowSizeLabel));
    public static string WarningThresholdLabel => Get(nameof(WarningThresholdLabel));
    public static string BadThresholdLabel => Get(nameof(BadThresholdLabel));
    public static string NetworkInterfaces => Get(nameof(NetworkInterfaces));
    public static string ShowNetworkInterfaces => Get(nameof(ShowNetworkInterfaces));
    public static string DnsManagement => Get(nameof(DnsManagement));
    public static string RevertDnsOnOutage => Get(nameof(RevertDnsOnOutage));
    public static string RestoreCustomDns => Get(nameof(RestoreCustomDns));
    public static string SystemIntegration => Get(nameof(SystemIntegration));
    public static string LanguageLabel => Get(nameof(LanguageLabel));
    public static string LanguageAuto => Get(nameof(LanguageAuto));
    public static string LanguageEnglish => Get(nameof(LanguageEnglish));
    public static string LanguageSimplifiedChinese => Get(nameof(LanguageSimplifiedChinese));
    public static string LaunchAtLogin => Get(nameof(LaunchAtLogin));
    public static string SaveSettings => Get(nameof(SaveSettings));
    public static string Cancel => Get(nameof(Cancel));
    public static string TrayPreferences => Get(nameof(TrayPreferences));
    public static string QuitPingTray => Get(nameof(QuitPingTray));
    public static string DnsMenu => Get(nameof(DnsMenu));
    public static string PacketLossModeActive => Get(nameof(PacketLossModeActive));
    public static string PacketLossModePassive => Get(nameof(PacketLossModePassive));
    public static string DnsSettingsUpdated => Get(nameof(DnsSettingsUpdated));
    public static string FailedStartNetsh => Get(nameof(FailedStartNetsh));
    public static string OperationCancelled => Get(nameof(OperationCancelled));
    public static string UnableDetermineExecutablePath => Get(nameof(UnableDetermineExecutablePath));
}
