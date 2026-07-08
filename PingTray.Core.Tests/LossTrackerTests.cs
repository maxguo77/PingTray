using PingTray.Core.Models;
using PingTray.Core.Services;
using Xunit;

namespace PingTray.Core.Tests;

public class LossTrackerTests
{
    [Fact]
    public void AllSuccess_ReportsZeroLoss()
    {
        var tracker = new LossTracker();
        for (var i = 0; i < 20; i++)
        {
            tracker.Record(true);
        }

        Assert.Equal(0.0, tracker.LossPercent);
        Assert.Equal(LossLevel.Good, tracker.Level);
    }

    [Fact]
    public void AllFailure_ReportsHundredPercentLoss()
    {
        var tracker = new LossTracker();
        for (var i = 0; i < 20; i++)
        {
            tracker.Record(false);
        }

        Assert.Equal(100.0, tracker.LossPercent);
        Assert.Equal(LossLevel.Bad, tracker.Level);
    }

    [Fact]
    public void MixedResults_ComputesPercentage()
    {
        var tracker = new LossTracker();
        // 2 failures out of 10 = 20%
        for (var i = 0; i < 8; i++) tracker.Record(true);
        tracker.Record(false);
        tracker.Record(false);

        Assert.Equal(20.0, tracker.LossPercent, 3);
        Assert.Equal(LossLevel.Bad, tracker.Level); // 20% >= 10% bad threshold
    }

    [Fact]
    public void Window_SlidesAndDropsOldest()
    {
        var tracker = new LossTracker(new LossTracker.Configuration(10, 3.0, 10.0));
        // Fill with 10 failures, then 10 successes -> only successes remain.
        for (var i = 0; i < 10; i++) tracker.Record(false);
        for (var i = 0; i < 10; i++) tracker.Record(true);

        Assert.Equal(10, tracker.SampleCount);
        Assert.Equal(0.0, tracker.LossPercent);
    }

    [Fact]
    public void HasEnoughSamples_RequiresTen()
    {
        var tracker = new LossTracker();
        for (var i = 0; i < 9; i++) tracker.Record(true);
        Assert.False(tracker.HasEnoughSamples);

        tracker.Record(true);
        Assert.True(tracker.HasEnoughSamples);
    }

    [Fact]
    public void NotCountable_IsIgnored()
    {
        var tracker = new LossTracker();
        tracker.Record(false, isCountable: false);
        Assert.Equal(0, tracker.SampleCount);
    }

    [Theory]
    [InlineData(5, 10)]      // below minimum -> clamped to 10
    [InlineData(1000, 500)]  // above maximum -> clamped to 500
    [InlineData(50, 50)]     // within range -> unchanged
    public void Configuration_ClampsWindowSize(int requested, int expected)
    {
        var config = new LossTracker.Configuration(requested, 3.0, 10.0).Clamped();
        Assert.Equal(expected, config.WindowSize);
    }

    [Fact]
    public void Configuration_EnforcesBadAboveWarning()
    {
        var config = new LossTracker.Configuration(50, 5.0, 2.0).Clamped();
        Assert.True(config.BadThreshold > config.WarningThreshold);
    }

    [Fact]
    public void Configuration_EnforcesBadAboveClampedNegativeWarning()
    {
        var config = new LossTracker.Configuration(50, -10.0, -20.0).Clamped();

        Assert.Equal(0.1, config.WarningThreshold);
        Assert.True(config.BadThreshold > config.WarningThreshold);
    }

    [Fact]
    public void Configuration_ReplacesNonFiniteThresholds()
    {
        var config = new LossTracker.Configuration(50, double.NaN, double.PositiveInfinity).Clamped();

        Assert.True(double.IsFinite(config.WarningThreshold));
        Assert.True(double.IsFinite(config.BadThreshold));
        Assert.True(config.BadThreshold > config.WarningThreshold);
    }

    [Fact]
    public void UpdateConfiguration_TrimsToSmallerWindow()
    {
        var tracker = new LossTracker(new LossTracker.Configuration(50, 3.0, 10.0));
        for (var i = 0; i < 30; i++) tracker.Record(true);

        tracker.UpdateConfiguration(new LossTracker.Configuration(10, 3.0, 10.0));
        Assert.Equal(10, tracker.SampleCount);
    }

    [Fact]
    public void Reset_ClearsState()
    {
        var tracker = new LossTracker();
        for (var i = 0; i < 10; i++) tracker.Record(false);
        tracker.Reset();

        Assert.Equal(0, tracker.SampleCount);
        Assert.Equal(0.0, tracker.LossPercent);
        Assert.Equal(LossLevel.Good, tracker.Level);
    }
}
