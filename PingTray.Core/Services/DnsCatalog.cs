using PingTray.Core.Localization;
using PingTray.Core.Models;

namespace PingTray.Core.Services;

/// <summary>
/// Pure DNS naming helpers. Ports the macOS DNSManager name-map and
/// displayName / custom-DNS parsing logic (no networking).
/// </summary>
public static class DnsCatalog
{
    /// <summary>Well-known DNS server display names, keyed by IP.</summary>
    public static IReadOnlyDictionary<string, string> NameMap { get; } = new Dictionary<string, string>
    {
        ["1.1.1.1"] = "Cloudflare",
        ["8.8.8.8"] = "Google",
        ["9.9.9.9"] = "Quad9",
        ["127.0.0.1"] = "dnscrypt-proxy",
        ["114.114.114.114"] = "114DNS"
    };

    /// <summary>
    /// Human-readable name for a DNS server IP, considering the built-in map and
    /// the user's configured custom DNS ("IP" or "IP Name" format).
    /// </summary>
    public static string DisplayName(string dnsServer, string customDns)
    {
        if (NameMap.TryGetValue(dnsServer, out var known))
        {
            return known;
        }

        if (!string.IsNullOrEmpty(customDns))
        {
            var parts = customDns.Split(' ');
            if (parts.Length >= 2)
            {
                var addr = parts[0];
                var name = string.Join(' ', parts.Skip(1));
                if (dnsServer == addr)
                {
                    return name;
                }
            }
            else if (dnsServer == customDns)
            {
                return AppStrings.Format("CustomDnsName", customDns);
            }
        }

        return dnsServer;
    }

    /// <summary>Extracts the IP portion of the configured custom DNS, or null if unset.</summary>
    public static string? GetCustomDnsIp(string customDns)
    {
        if (string.IsNullOrEmpty(customDns))
        {
            return null;
        }

        return customDns.Split(' ')[0];
    }

    /// <summary>A selectable DNS preset shown in the tray menu.</summary>
    /// <param name="Label">Display label (with emoji), e.g. "☁️ Cloudflare (1.1.1.1)".</param>
    /// <param name="Address">DNS IP, or null for "System Default".</param>
    public readonly record struct DnsOption(string Label, string? Address);

    /// <summary>
    /// Builds the ordered DNS option list for the menu, matching the macOS layout:
    /// System Default and dnscrypt-proxy pinned first, the rest sorted
    /// alphabetically, optional custom entry appended before sorting.
    /// </summary>
    public static IReadOnlyList<DnsOption> BuildMenuOptions(string customDns)
    {
        var systemDefault = new DnsOption($"🏠 {AppStrings.Get("SystemDefault")}", null);
        var dnscrypt = new DnsOption("🔒 dnscrypt-proxy (127.0.0.1)", "127.0.0.1");

        var rest = new List<DnsOption>
        {
            new("☁️ Cloudflare (1.1.1.1)", "1.1.1.1"),
            new("🔍 Google (8.8.8.8)", "8.8.8.8"),
            new("🛡 Quad9 (9.9.9.9)", "9.9.9.9"),
            new("🌏 114DNS (114.114.114.114)", "114.114.114.114")
        };

        var customIp = GetCustomDnsIp(customDns);
        if (customIp is not null)
        {
            var name = DisplayName(customIp, customDns);
            rest.Add(new DnsOption($"⚙️ {name} ({customIp})", customIp));
        }

        rest.Sort((a, b) => string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase));

        var ordered = new List<DnsOption>(rest.Count + 2) { systemDefault, dnscrypt };
        ordered.AddRange(rest);
        return ordered;
    }
}
