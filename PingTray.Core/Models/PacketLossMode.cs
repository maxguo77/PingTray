using PingTray.Core.Localization;

namespace PingTray.Core.Models;

/// <summary>
/// Packet loss measurement strategy. Mirrors macOS PingManager.PacketLossMode.
/// </summary>
public enum PacketLossMode
{
    /// <summary>Counts the outcome of every regular ping.</summary>
    Passive,

    /// <summary>Fires periodic concurrent bursts to actively sample loss.</summary>
    Active
}

public static class PacketLossModeExtensions
{
    /// <summary>Lower-case wire/storage value, matching the macOS raw value ("passive"/"active").</summary>
    public static string ToWireValue(this PacketLossMode mode) =>
        mode == PacketLossMode.Active ? "active" : "passive";

    public static PacketLossMode ParseMode(string? raw) =>
        string.Equals(raw, "active", StringComparison.OrdinalIgnoreCase)
            ? PacketLossMode.Active
            : PacketLossMode.Passive;

    /// <summary>Capitalized label for display (e.g. "Active"), matching macOS displayName.</summary>
    public static string DisplayName(this PacketLossMode mode) =>
        mode == PacketLossMode.Active
            ? AppStrings.PacketLossModeActive
            : AppStrings.PacketLossModePassive;
}
