using PingTray.Core.Models;

namespace PingTray.Core.Formatting;

/// <summary>A platform-neutral 8-bit-per-channel RGBA color.</summary>
public readonly record struct Rgba(byte R, byte G, byte B, byte A = 255);

/// <summary>
/// Pure color mapping for the tray icon. Ports the color logic from
/// StatusIconRenderer.swift (latency band gradient, sRGB interpolation, ring
/// color) without any drawing dependency, so it is UI-agnostic and testable.
/// The platform layer feeds these colors into its drawing API.
/// </summary>
public static class StatusColors
{
    // Approximate Apple system colors used by the macOS app.
    private static readonly Rgba SystemGreen = new(40, 205, 65);
    private static readonly Rgba SystemYellow = new(255, 204, 0);
    private static readonly Rgba SystemOrange = new(255, 149, 0);
    private static readonly Rgba SystemRed = new(255, 59, 48);
    private static readonly Rgba SystemPurple = new(175, 82, 222);
    private static readonly Rgba DarkGray = new(102, 102, 102);      // 0.4 * 255
    private static readonly Rgba CollectingGray = new(153, 153, 153); // 0.6 * 255

    /// <summary>Inner-circle fill color representing latency / connection status.</summary>
    public static Rgba FillColor(PingStatus status, int? latencyMs) => status switch
    {
        PingStatus.CaptivePortal => SystemPurple,
        PingStatus.Bad => DarkGray,
        _ => latencyMs is { } ms ? LatencyBandColor(ms) : DarkGray
    };

    /// <summary>Outer-ring color representing packet loss level (gray while collecting).</summary>
    public static Rgba RingColor(LossLevel level, bool hasEnoughSamples)
    {
        if (!hasEnoughSamples)
        {
            return CollectingGray;
        }

        return level switch
        {
            LossLevel.Good => SystemGreen,
            LossLevel.Warning => SystemYellow,
            _ => SystemRed
        };
    }

    /// <summary>5-band latency gradient: green → yellow → orange → red.</summary>
    public static Rgba LatencyBandColor(int latency) => latency switch
    {
        < 50 => SystemGreen,
        < 100 => Interpolate(SystemGreen, SystemYellow, (latency - 50) / 50.0),
        < 200 => Interpolate(SystemYellow, SystemOrange, (latency - 100) / 100.0),
        < 400 => Interpolate(SystemOrange, SystemRed, (latency - 200) / 200.0),
        _ => SystemRed
    };

    /// <summary>Linear interpolation between two colors (sRGB component blend).</summary>
    public static Rgba Interpolate(Rgba from, Rgba to, double fraction)
    {
        var f = Math.Clamp(fraction, 0.0, 1.0);
        return new Rgba(
            Lerp(from.R, to.R, f),
            Lerp(from.G, to.G, f),
            Lerp(from.B, to.B, f),
            Lerp(from.A, to.A, f));
    }

    private static byte Lerp(byte a, byte b, double f) =>
        (byte)Math.Round(a + f * (b - a));
}
