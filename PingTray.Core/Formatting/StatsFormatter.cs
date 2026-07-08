using PingTray.Core.Localization;
using PingTray.Core.Services;

namespace PingTray.Core.Formatting;

/// <summary>
/// Pure text formatters for the menu rows. Ports the formatting helpers that
/// lived in the macOS AppDelegate (graphTitle, statsTitle, packetLossTitle,
/// currentDNSSummary) so they can be unit-tested independently of the UI.
/// </summary>
public static class StatsFormatter
{
    /// <summary>"Trend  ▁▂▃…" row, or empty when there is no history.</summary>
    public static string GraphTitle(IReadOnlyList<int> pings)
    {
        if (pings.Count == 0)
        {
            return "";
        }

        return AppStrings.Format("TrendTitle", SparklineRenderer.Render(pings));
    }

    /// <summary>"avg X | med Y | min Z | max W" row, or empty when there is no history.</summary>
    public static string StatsTitle(IReadOnlyList<int> pings)
    {
        if (pings.Count == 0)
        {
            return "";
        }

        var avg = pings.Sum() / pings.Count; // integer division, matching macOS
        var sorted = pings.OrderBy(p => p).ToArray();
        var min = sorted[0];
        var max = sorted[^1];

        int median;
        if (sorted.Length % 2 == 0)
        {
            var upper = sorted.Length / 2;
            median = (sorted[upper - 1] + sorted[upper]) / 2;
        }
        else
        {
            median = sorted[sorted.Length / 2];
        }

        return AppStrings.Format("StatsTitle", avg, median, min, max);
    }

    /// <summary>
    /// "Loss  X% | mode | n/window" row. Empty until the first sample arrives;
    /// shows "collecting" until <paramref name="hasEnoughSamples"/> is true.
    /// </summary>
    public static string PacketLossTitle(
        double lossPercent,
        string mode,
        int sampleCount,
        int windowSize,
        bool hasEnoughSamples)
    {
        if (!hasEnoughSamples && sampleCount == 0)
        {
            return "";
        }

        var modeLabel = mode.ToLowerInvariant();
        if (hasEnoughSamples)
        {
            return AppStrings.Format(
                "PacketLossReady",
                lossPercent,
                modeLabel,
                sampleCount,
                windowSize);
        }

        return AppStrings.Format("PacketLossCollecting", modeLabel, sampleCount, windowSize);
    }

    /// <summary>
    /// "Current: name1, name2 +N more" DNS summary line. Shows up to two names.
    /// </summary>
    public static string CurrentDnsSummary(IReadOnlyList<string> resolvers, string customDns)
    {
        if (resolvers.Count == 0)
        {
            return AppStrings.Get("CurrentDnsUnavailable");
        }

        var names = resolvers.Select(r => DnsCatalog.DisplayName(r, customDns)).ToArray();
        const int maxShown = 2;
        if (names.Length > maxShown)
        {
            var shown = string.Join(", ", names.Take(maxShown));
            return AppStrings.Format("CurrentDnsMore", shown, names.Length - maxShown);
        }

        return AppStrings.Format("CurrentDnsSummary", string.Join(", ", names));
    }
}
