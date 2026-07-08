namespace PingTray.Core.Formatting;

/// <summary>
/// Renders a Unicode block sparkline from ping history. Direct port of
/// SparklineRenderer.swift.
/// </summary>
public static class SparklineRenderer
{
    private static readonly string[] Blocks = { "▁", "▂", "▃", "▄", "▅", "▆", "▇", "█" };

    private const int MaxPoints = 20;

    /// <summary>
    /// Renders up to the last 20 pings as block characters normalized to the
    /// min/max range. When all values are equal, returns the lowest block.
    /// </summary>
    public static string Render(IReadOnlyList<int> pings)
    {
        if (pings.Count == 0)
        {
            return "";
        }

        var min = pings[0];
        var max = pings[0];
        foreach (var p in pings)
        {
            if (p < min) min = p;
            if (p > max) max = p;
        }

        if (max <= min)
        {
            return string.Concat(Enumerable.Repeat(Blocks[0], Math.Min(pings.Count, MaxPoints)));
        }

        var range = max - min;
        var start = Math.Max(0, pings.Count - MaxPoints);

        var sb = new System.Text.StringBuilder(pings.Count - start);
        for (var i = start; i < pings.Count; i++)
        {
            var normalized = (double)(pings[i] - min) / range;
            var idx = (int)(normalized * (Blocks.Length - 1));
            idx = Math.Clamp(idx, 0, Blocks.Length - 1);
            sb.Append(Blocks[idx]);
        }

        return sb.ToString();
    }
}
