using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using PingTray.Core.Abstractions;
using PingTray.Core.Localization;
using PingTray.Core.Models;

namespace PingTray.Presentation.ViewModels;

public sealed record LanguageOption(AppLanguage Value, string Label);

/// <summary>Platform-neutral preferences state and validation.</summary>
public sealed partial class PreferencesViewModel : ObservableObject
{
    private readonly ISettingsService _settings;

    [ObservableProperty] private string _pingInterval = "";
    [ObservableProperty] private string _pingHost = "";
    [ObservableProperty] private string _highPingThreshold = "";
    [ObservableProperty] private string _customDns = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActiveFieldsEnabled))]
    private bool _isActiveMode;

    [ObservableProperty] private string _probeInterval = "";
    [ObservableProperty] private string _burstSize = "";
    [ObservableProperty] private string _windowSize = "";
    [ObservableProperty] private string _warningThreshold = "";
    [ObservableProperty] private string _badThreshold = "";

    [ObservableProperty] private bool _revertDns;
    [ObservableProperty] private bool _restoreDns;
    [ObservableProperty] private bool _showNetworkInterfaces;
    [ObservableProperty] private bool _launchAtLogin;
    [ObservableProperty] private AppLanguage _selectedLanguage;

    public bool ActiveFieldsEnabled => IsActiveMode;
    public IReadOnlyList<LanguageOption> LanguageOptions { get; }
    public event Action? Saved;

    public PreferencesViewModel(ISettingsService settings)
    {
        _settings = settings;
        LanguageOptions =
        [
            new(AppLanguage.Auto, AppStrings.LanguageAuto),
            new(AppLanguage.English, AppStrings.LanguageEnglish),
            new(AppLanguage.SimplifiedChinese, AppStrings.LanguageSimplifiedChinese)
        ];
        Load();
    }

    private void Load()
    {
        var s = _settings.Load();
        var inv = CultureInfo.InvariantCulture;

        PingInterval = s.PingInterval.ToString(inv);
        PingHost = s.PingHost;
        HighPingThreshold = s.HighPingThreshold.ToString(inv);
        CustomDns = s.CustomDnsServer;

        IsActiveMode = s.PacketLossMode == PacketLossMode.Active;
        ProbeInterval = s.PacketLossProbeInterval.ToString(inv);
        BurstSize = s.PacketLossBurstSize.ToString(inv);
        WindowSize = s.PacketLossWindowSize.ToString(inv);
        WarningThreshold = s.PacketLossWarningThreshold.ToString(inv);
        BadThreshold = s.PacketLossBadThreshold.ToString(inv);

        RevertDns = s.RevertDnsOnCaptivePortal;
        RestoreDns = s.RestoreCustomDnsAfterCaptive;
        ShowNetworkInterfaces = s.ShowNetworkInterfaces;
        LaunchAtLogin = s.LaunchAtLogin;
        SelectedLanguage = LocalizationService.Normalize(s.Language);
    }

    public (string Title, string Message)? Save()
    {
        if (!TryParseFiniteDouble(PingInterval, out var interval))
        {
            return LocalizedError("InvalidPingIntervalTitle", "InvalidPingIntervalMessage");
        }

        if (!TryParseFiniteDouble(ProbeInterval, out var probeInterval))
        {
            return LocalizedError("InvalidProbeIntervalTitle", "InvalidProbeIntervalMessage");
        }

        if (!TryParseFiniteDouble(WarningThreshold, out var warn))
        {
            return LocalizedError("InvalidWarningThresholdTitle", "InvalidWarningThresholdMessage");
        }

        if (!TryParseFiniteDouble(BadThreshold, out var bad))
        {
            return LocalizedError("InvalidBadThresholdTitle", "InvalidBadThresholdMessage");
        }

        interval = Math.Max(1.0, interval);
        probeInterval = Math.Max(1.0, probeInterval);
        warn = Math.Max(0.1, warn);

        var host = PingHost.Trim();
        var highPing = Math.Max(1, ParseInt(HighPingThreshold, 200));
        var customDns = CustomDns.Trim();
        var burstSize = Math.Clamp(ParseInt(BurstSize, 5), 1, 100);
        var windowSize = Math.Clamp(ParseInt(WindowSize, 50), 10, 500);

        if (!Uri.TryCreate(host, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            string.IsNullOrEmpty(uri.Host))
        {
            return LocalizedError("InvalidTargetHostTitle", "InvalidTargetHostMessage");
        }

        if (!string.IsNullOrEmpty(customDns))
        {
            var ip = customDns.Split(' ')[0];
            if (!IsValidIPv4(ip))
            {
                return LocalizedError("InvalidDnsServerTitle", "InvalidDnsServerMessage");
            }
        }

        if (bad <= warn)
        {
            return LocalizedError(
                "InvalidPacketLossThresholdsTitle",
                "InvalidPacketLossThresholdsMessage");
        }

        var settings = _settings.Load();
        settings.PingInterval = interval;
        settings.PingHost = host;
        settings.HighPingThreshold = highPing;
        settings.CustomDnsServer = customDns;
        settings.PacketLossMode = IsActiveMode ? PacketLossMode.Active : PacketLossMode.Passive;
        settings.PacketLossProbeInterval = probeInterval;
        settings.PacketLossBurstSize = burstSize;
        settings.PacketLossWindowSize = windowSize;
        settings.PacketLossWarningThreshold = warn;
        settings.PacketLossBadThreshold = bad;
        settings.RevertDnsOnCaptivePortal = RevertDns;
        settings.RestoreCustomDnsAfterCaptive = RestoreDns;
        settings.ShowNetworkInterfaces = ShowNetworkInterfaces;
        settings.LaunchAtLogin = LaunchAtLogin;
        settings.Language = LocalizationService.Normalize(SelectedLanguage);

        _settings.Save(settings);
        Saved?.Invoke();
        return null;
    }

    private static bool TryParseFiniteDouble(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
        double.IsFinite(value);

    private static int ParseInt(string text, int fallback) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;

    private static (string Title, string Message) LocalizedError(string titleKey, string messageKey) =>
        (AppStrings.Get(titleKey), AppStrings.Get(messageKey));

    private static bool IsValidIPv4(string address)
    {
        var parts = address.Split('.');
        return parts.Length == 4 &&
               parts.All(p => int.TryParse(p, out var n) && n is >= 0 and <= 255);
    }
}
