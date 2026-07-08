using PingTray.Core.Models;

namespace PingTray.Presentation.ViewModels;

/// <summary>
/// Platform-neutral state required to render a tray icon. WPF and WinUI hosts
/// can translate this value into their native icon representation.
/// </summary>
public readonly record struct TrayIconState(
    int? LatencyMs,
    LossLevel LossLevel,
    PingStatus PingStatus,
    bool HasEnoughLossSamples);
