using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using PingTray.Core.Formatting;
using PingTray.Core.Models;

namespace PingTray.Platform;

/// <summary>
/// Renders the combined tray icon with GDI+. Port of StatusIconRenderer.swift:
/// an outer ring for packet-loss level and an inner filled circle for latency.
/// Colors come from the UI-agnostic <see cref="StatusColors"/> in Core.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class TrayIconRenderer
{
    // macOS drew on an 18pt canvas; we render larger for crisp HiDPI scaling.
    private const int CanvasSize = 32;
    private const double SourceCanvas = 18.0;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr handle);

    /// <summary>
    /// Renders the status icon. The returned <see cref="Icon"/> owns its handle
    /// and should be disposed by the caller (e.g. when replacing the tray icon).
    /// </summary>
    public Icon Render(int? latencyMs, LossLevel lossLevel, PingStatus pingStatus, bool hasEnoughLossSamples)
    {
        using var bitmap = RenderBitmap(latencyMs, lossLevel, pingStatus, hasEnoughLossSamples);

        var hIcon = bitmap.GetHicon();
        try
        {
            // Clone so the managed Icon keeps its own copy and we can free the HICON.
            using var temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    /// <summary>Renders the status icon as a 32x32 ARGB bitmap (for non-icon consumers).</summary>
    public Bitmap RenderBitmap(int? latencyMs, LossLevel lossLevel, PingStatus pingStatus, bool hasEnoughLossSamples)
    {
        var bitmap = new Bitmap(CanvasSize, CanvasSize, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        const double scale = CanvasSize / SourceCanvas;
        var center = CanvasSize / 2.0;
        const double outerRadius = 7.0;
        const double ringWidth = 2.0;
        const double gap = 0.5;
        var innerRadius = outerRadius - ringWidth - gap;

        // Outer ring (packet loss). The arc is stroked at radius (outer - ringWidth/2).
        var ringColor = ToColor(StatusColors.RingColor(lossLevel, hasEnoughLossSamples));
        var ringStrokeRadius = (outerRadius - ringWidth / 2) * scale;
        using (var pen = new Pen(ringColor, (float)(ringWidth * scale)))
        {
            DrawCenteredCircle(g, center, ringStrokeRadius, pen);
        }

        // Inner filled circle (latency / status).
        var fillColor = ToColor(StatusColors.FillColor(pingStatus, latencyMs));
        using (var brush = new SolidBrush(fillColor))
        {
            FillCenteredCircle(g, center, innerRadius * scale, brush);
        }

        return bitmap;
    }

    private static void DrawCenteredCircle(Graphics g, double center, double radius, Pen pen)
    {
        var d = (float)(radius * 2);
        var x = (float)(center - radius);
        g.DrawEllipse(pen, x, x, d, d);
    }

    private static void FillCenteredCircle(Graphics g, double center, double radius, Brush brush)
    {
        var d = (float)(radius * 2);
        var x = (float)(center - radius);
        g.FillEllipse(brush, x, x, d, d);
    }

    private static Color ToColor(Rgba rgba) => Color.FromArgb(rgba.A, rgba.R, rgba.G, rgba.B);
}
