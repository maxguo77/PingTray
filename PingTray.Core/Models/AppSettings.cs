namespace PingTray.Core.Models;

/// <summary>
/// Strongly-typed application settings. Replaces the macOS per-key UserDefaults
/// access (UserDefaultsKeys.swift). Persisted as JSON by the platform layer.
/// Defaults match the macOS app exactly.
/// </summary>
public sealed class AppSettings
{
    private AppLanguage _language = AppLanguage.Auto;

    public AppLanguage Language
    {
        get => _language;
        set => _language = Localization.LocalizationService.Normalize(value);
    }
    public string PingHost { get; set; } = DefaultPingHost;
    public double PingInterval { get; set; } = 5.0;
    public int HighPingThreshold { get; set; } = 200;

    public string CustomDnsServer { get; set; } = "";
    public string LastCustomDns { get; set; } = "";
    public bool RevertDnsOnCaptivePortal { get; set; }
    public bool RestoreCustomDnsAfterCaptive { get; set; }

    public bool ShowNetworkInterfaces { get; set; } = true;
    public bool LaunchAtLogin { get; set; }

    public PacketLossMode PacketLossMode { get; set; } = PacketLossMode.Passive;
    public int PacketLossWindowSize { get; set; } = 50;
    public double PacketLossWarningThreshold { get; set; } = 3.0;
    public double PacketLossBadThreshold { get; set; } = 10.0;
    public double PacketLossProbeInterval { get; set; } = 30.0;
    public int PacketLossBurstSize { get; set; } = 5;

    public const string DefaultPingHost = "https://www.google.com";

    /// <summary>
    /// Returns a copy with all values clamped to safe ranges, mirroring the
    /// clamping done in PingManager.reloadSettingsFromDefaults and
    /// LossTracker.Configuration.clamped on macOS.
    /// </summary>
    public AppSettings Clamped()
    {
        var warning = Math.Max(0.1, PacketLossWarningThreshold);
        var bad = Math.Max(warning + 0.1, PacketLossBadThreshold);
        return new AppSettings
        {
            Language = Localization.LocalizationService.Normalize(Language),
            PingHost = string.IsNullOrWhiteSpace(PingHost) ? DefaultPingHost : PingHost.Trim(),
            PingInterval = PingInterval > 0 ? PingInterval : 5.0,
            HighPingThreshold = Math.Max(1, HighPingThreshold),
            CustomDnsServer = CustomDnsServer ?? "",
            LastCustomDns = LastCustomDns ?? "",
            RevertDnsOnCaptivePortal = RevertDnsOnCaptivePortal,
            RestoreCustomDnsAfterCaptive = RestoreCustomDnsAfterCaptive,
            ShowNetworkInterfaces = ShowNetworkInterfaces,
            LaunchAtLogin = LaunchAtLogin,
            PacketLossMode = PacketLossMode,
            PacketLossWindowSize = Math.Clamp(PacketLossWindowSize <= 0 ? 50 : PacketLossWindowSize, 10, 500),
            PacketLossWarningThreshold = warning,
            PacketLossBadThreshold = bad,
            PacketLossProbeInterval = Math.Max(1.0, PacketLossProbeInterval <= 0 ? 30.0 : PacketLossProbeInterval),
            PacketLossBurstSize = Math.Clamp(PacketLossBurstSize <= 0 ? 5 : PacketLossBurstSize, 1, 100)
        };
    }

    public AppSettings Clone() => (AppSettings)MemberwiseClone();
}
