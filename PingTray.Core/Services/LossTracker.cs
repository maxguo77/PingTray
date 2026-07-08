using PingTray.Core.Models;

namespace PingTray.Core.Services;

/// <summary>
/// Pure in-memory packet loss calculator. Tracks a rolling window of
/// success/failure results and computes loss percentage. Contains no networking
/// or timer logic. Direct port of LossTracker.swift.
/// </summary>
public sealed class LossTracker
{
    /// <summary>Clampable configuration for the loss window and thresholds.</summary>
    public sealed record Configuration(int WindowSize, double WarningThreshold, double BadThreshold)
    {
        public static Configuration Default { get; } = new(50, 3.0, 10.0);

        /// <summary>Returns a copy with values clamped to safe ranges.</summary>
        public Configuration Clamped()
        {
            var warning = double.IsFinite(WarningThreshold)
                ? Math.Max(0.1, WarningThreshold)
                : Default.WarningThreshold;
            var bad = double.IsFinite(BadThreshold)
                ? Math.Max(warning + 0.1, BadThreshold)
                : Math.Max(warning + 0.1, Default.BadThreshold);

            return new Configuration(
                WindowSize: Math.Clamp(WindowSize, 10, 500),
                WarningThreshold: warning,
                BadThreshold: bad);
        }
    }

    private readonly List<bool> _window = new();
    private Configuration _config;

    /// <summary>Current packet loss percentage (0.0–100.0).</summary>
    public double LossPercent { get; private set; }

    /// <summary>Current classified loss level.</summary>
    public LossLevel Level { get; private set; } = LossLevel.Good;

    /// <summary>Number of countable samples currently in the window.</summary>
    public int SampleCount => _window.Count;

    /// <summary>Whether enough samples exist for a meaningful reading.</summary>
    public bool HasEnoughSamples => _window.Count >= 10;

    public LossTracker(Configuration? config = null)
    {
        _config = (config ?? Configuration.Default).Clamped();
    }

    /// <summary>
    /// Records a probe result.
    /// </summary>
    /// <param name="success">Whether the probe succeeded.</param>
    /// <param name="isCountable">If false, the result is ignored (e.g. captive portal detections).</param>
    public void Record(bool success, bool isCountable = true)
    {
        if (!isCountable)
        {
            return;
        }

        _window.Add(success);
        TrimToWindow();
        Recalculate();
    }

    /// <summary>Updates configuration, trimming the window if the new size is smaller.</summary>
    public void UpdateConfiguration(Configuration newConfig)
    {
        _config = newConfig.Clamped();
        TrimToWindow();
        Recalculate();
    }

    /// <summary>Clears all history and resets to the initial state.</summary>
    public void Reset()
    {
        _window.Clear();
        LossPercent = 0.0;
        Level = LossLevel.Good;
    }

    private void TrimToWindow()
    {
        var excess = _window.Count - _config.WindowSize;
        if (excess > 0)
        {
            _window.RemoveRange(0, excess);
        }
    }

    private void Recalculate()
    {
        if (_window.Count == 0)
        {
            LossPercent = 0.0;
            Level = LossLevel.Good;
            return;
        }

        var failures = _window.Count(success => !success);
        LossPercent = (double)failures / _window.Count * 100.0;

        if (LossPercent >= _config.BadThreshold)
        {
            Level = LossLevel.Bad;
        }
        else if (LossPercent >= _config.WarningThreshold)
        {
            Level = LossLevel.Warning;
        }
        else
        {
            Level = LossLevel.Good;
        }
    }
}
