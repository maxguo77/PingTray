using PingTray.Core.Formatting;
using PingTray.Core.Localization;
using PingTray.Core.Models;
using Xunit;

namespace PingTray.Core.Tests;

public class StatsFormatterTests
{
    [Fact]
    public void GraphTitle_EmptyForNoPings()
    {
        Assert.Equal("", StatsFormatter.GraphTitle(Array.Empty<int>()));
    }

    [Fact]
    public void GraphTitle_PrefixesTrend()
    {
        Assert.StartsWith("Trend  ", StatsFormatter.GraphTitle(new[] { 10, 20, 30 }));
    }

    [Fact]
    public void StatsTitle_OddCount_UsesMiddleValueAsMedian()
    {
        var result = StatsFormatter.StatsTitle(new[] { 10, 20, 30 });
        Assert.Equal("avg 20ms | med 20ms | min 10ms | max 30ms", result);
    }

    [Fact]
    public void StatsTitle_EvenCount_AveragesTwoMiddleValues()
    {
        var result = StatsFormatter.StatsTitle(new[] { 10, 20, 30, 40 });
        // avg = 100/4 = 25, median = (20+30)/2 = 25
        Assert.Equal("avg 25ms | med 25ms | min 10ms | max 40ms", result);
    }

    [Fact]
    public void StatsTitle_EmptyForNoPings()
    {
        Assert.Equal("", StatsFormatter.StatsTitle(Array.Empty<int>()));
    }

    [Fact]
    public void PacketLossTitle_EmptyBeforeFirstSample()
    {
        Assert.Equal("", StatsFormatter.PacketLossTitle(0, "passive", 0, 50, false));
    }

    [Fact]
    public void PacketLossTitle_CollectingWhenNotEnoughSamples()
    {
        var result = StatsFormatter.PacketLossTitle(0, "Passive", 5, 50, false);
        Assert.Equal("Loss  collecting | passive | 5/50", result);
    }

    [Fact]
    public void PacketLossTitle_ReadyFormat()
    {
        var result = StatsFormatter.PacketLossTitle(12.5, "Active", 50, 50, true);
        Assert.Equal("Loss  12.5% | active | 50/50", result);
    }

    [Fact]
    public void CurrentDnsSummary_UnavailableWhenEmpty()
    {
        Assert.Equal("Current: Unavailable", StatsFormatter.CurrentDnsSummary(Array.Empty<string>(), ""));
    }

    [Fact]
    public void CurrentDnsSummary_NamesKnownServers()
    {
        var result = StatsFormatter.CurrentDnsSummary(new[] { "8.8.8.8", "1.1.1.1" }, "");
        Assert.Equal("Current: Google, Cloudflare", result);
    }

    [Fact]
    public void CurrentDnsSummary_CapsAtTwoWithMoreSuffix()
    {
        var result = StatsFormatter.CurrentDnsSummary(new[] { "8.8.8.8", "1.1.1.1", "9.9.9.9" }, "");
        Assert.Equal("Current: Google, Cloudflare +1 more", result);
    }

    [Fact]
    public void Formatters_UseSimplifiedChineseResources()
    {
        LocalizationService.Apply(AppLanguage.SimplifiedChinese);
        try
        {
            Assert.StartsWith("趋势  ", StatsFormatter.GraphTitle(new[] { 10, 20 }));
            Assert.Equal(
                "平均 20毫秒 | 中位 20毫秒 | 最低 10毫秒 | 最高 30毫秒",
                StatsFormatter.StatsTitle(new[] { 10, 20, 30 }));
            Assert.Equal(
                "丢包  采集中 | 被动 | 5/50",
                StatsFormatter.PacketLossTitle(0, PacketLossMode.Passive.DisplayName(), 5, 50, false));
            Assert.Equal(
                "当前：Google, Cloudflare，另有 1 个",
                StatsFormatter.CurrentDnsSummary(new[] { "8.8.8.8", "1.1.1.1", "9.9.9.9" }, ""));
        }
        finally
        {
            LocalizationService.Apply(AppLanguage.English);
        }
    }
}
