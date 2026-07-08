namespace PingTray.Core.Models;

/// <summary>
/// Current state of the latency probe. Mirrors macOS PingManager.PingStatus.
/// </summary>
public enum PingStatus
{
    Good,
    Warning,
    Bad,
    CaptivePortal
}
