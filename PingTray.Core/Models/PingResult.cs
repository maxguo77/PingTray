namespace PingTray.Core.Models;

/// <summary>
/// Outcome of a single latency probe. Mirrors macOS PingManager.PingResult.
/// </summary>
/// <param name="Status">Classified status of the probe.</param>
/// <param name="Message">Human-readable headline (e.g. "Ping: 42ms").</param>
/// <param name="LatencyMs">Round-trip time in milliseconds, or null when unavailable.</param>
/// <param name="Success">Whether the probe reached the target.</param>
/// <param name="IsCountable">
/// Whether this result should feed the packet-loss window. Captive-portal
/// detections are not countable.
/// </param>
public readonly record struct PingResult(
    PingStatus Status,
    string Message,
    int? LatencyMs,
    bool Success,
    bool IsCountable)
{
    /// <summary>
    /// Seconds elapsed since the current outage began. Populated for genuine
    /// network failures so presentation layers can reformat the result later.
    /// </summary>
    public int? OutageDurationSeconds { get; init; }
}
