using PingTray.Core.Models;
using Xunit;

namespace PingTray.Core.Tests;

public class AppSettingsTests
{
    [Fact]
    public void Defaults_MatchMacOsValues()
    {
        var s = new AppSettings();
        Assert.Equal(AppLanguage.Auto, s.Language);
        Assert.Equal("https://www.google.com", s.PingHost);
        Assert.Equal(5.0, s.PingInterval);
        Assert.Equal(200, s.HighPingThreshold);
        Assert.True(s.ShowNetworkInterfaces);
        Assert.Equal(PacketLossMode.Passive, s.PacketLossMode);
        Assert.Equal(50, s.PacketLossWindowSize);
        Assert.Equal(3.0, s.PacketLossWarningThreshold);
        Assert.Equal(10.0, s.PacketLossBadThreshold);
        Assert.Equal(30.0, s.PacketLossProbeInterval);
        Assert.Equal(5, s.PacketLossBurstSize);
    }

    [Fact]
    public void Clamped_InvalidLanguageFallsBackToAuto()
    {
        var settings = new AppSettings { Language = (AppLanguage)999 }.Clamped();

        Assert.Equal(AppLanguage.Auto, settings.Language);
    }

    [Fact]
    public void Clamped_FixesOutOfRangeValues()
    {
        var s = new AppSettings
        {
            PingHost = "  ",
            PingInterval = -1,
            HighPingThreshold = 0,
            PacketLossWindowSize = 5,
            PacketLossWarningThreshold = 0,
            PacketLossBadThreshold = 0,
            PacketLossProbeInterval = 0,
            PacketLossBurstSize = 0
        }.Clamped();

        Assert.Equal("https://www.google.com", s.PingHost);
        Assert.Equal(5.0, s.PingInterval);
        Assert.Equal(1, s.HighPingThreshold);
        Assert.Equal(10, s.PacketLossWindowSize);
        Assert.True(s.PacketLossWarningThreshold >= 0.1);
        Assert.True(s.PacketLossBadThreshold > s.PacketLossWarningThreshold);
        Assert.Equal(30.0, s.PacketLossProbeInterval);
        Assert.Equal(5, s.PacketLossBurstSize);
    }

    [Fact]
    public void Clamped_CapsLargeWindowAndBurst()
    {
        var s = new AppSettings
        {
            PacketLossWindowSize = 9999,
            PacketLossBurstSize = 9999
        }.Clamped();

        Assert.Equal(500, s.PacketLossWindowSize);
        Assert.Equal(100, s.PacketLossBurstSize);
    }
}
