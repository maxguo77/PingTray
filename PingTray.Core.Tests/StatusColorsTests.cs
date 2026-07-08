using PingTray.Core.Formatting;
using PingTray.Core.Models;
using Xunit;

namespace PingTray.Core.Tests;

public class StatusColorsTests
{
    [Fact]
    public void CaptivePortal_IsPurple()
    {
        var color = StatusColors.FillColor(PingStatus.CaptivePortal, null);
        Assert.Equal(new Rgba(175, 82, 222), color);
    }

    [Fact]
    public void Bad_IsDarkGray()
    {
        var color = StatusColors.FillColor(PingStatus.Bad, null);
        Assert.Equal(new Rgba(102, 102, 102), color);
    }

    [Fact]
    public void GoodWithoutLatency_FallsBackToDarkGray()
    {
        var color = StatusColors.FillColor(PingStatus.Good, null);
        Assert.Equal(new Rgba(102, 102, 102), color);
    }

    [Fact]
    public void LowLatency_IsGreen()
    {
        var color = StatusColors.FillColor(PingStatus.Good, 20);
        Assert.Equal(new Rgba(40, 205, 65), color);
    }

    [Fact]
    public void VeryHighLatency_IsRed()
    {
        var color = StatusColors.FillColor(PingStatus.Warning, 800);
        Assert.Equal(new Rgba(255, 59, 48), color);
    }

    [Fact]
    public void Interpolate_AtZero_ReturnsStart()
    {
        var start = new Rgba(0, 0, 0);
        var end = new Rgba(100, 200, 50);
        Assert.Equal(start, StatusColors.Interpolate(start, end, 0.0));
    }

    [Fact]
    public void Interpolate_AtOne_ReturnsEnd()
    {
        var start = new Rgba(0, 0, 0);
        var end = new Rgba(100, 200, 50);
        Assert.Equal(end, StatusColors.Interpolate(start, end, 1.0));
    }

    [Fact]
    public void Interpolate_AtHalf_ReturnsMidpoint()
    {
        var result = StatusColors.Interpolate(new Rgba(0, 0, 0), new Rgba(100, 100, 100), 0.5);
        Assert.Equal(new Rgba(50, 50, 50), result);
    }

    [Fact]
    public void RingColor_CollectingWhenNotEnoughSamples()
    {
        var color = StatusColors.RingColor(LossLevel.Bad, hasEnoughSamples: false);
        Assert.Equal(new Rgba(153, 153, 153), color);
    }

    [Theory]
    [InlineData(LossLevel.Good, 40, 205, 65)]
    [InlineData(LossLevel.Warning, 255, 204, 0)]
    [InlineData(LossLevel.Bad, 255, 59, 48)]
    public void RingColor_MapsLevelToColor(LossLevel level, byte r, byte g, byte b)
    {
        var color = StatusColors.RingColor(level, hasEnoughSamples: true);
        Assert.Equal(new Rgba(r, g, b), color);
    }
}
