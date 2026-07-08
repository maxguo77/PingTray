namespace PingTray.Core.Models;

/// <summary>
/// Classified packet loss severity. Mirrors macOS LossTracker.LossLevel.
/// </summary>
public enum LossLevel
{
    Good,
    Warning,
    Bad
}
