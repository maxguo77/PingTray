namespace PingTray.Core.Abstractions;

/// <summary>An up, non-loopback interface and one of its routable IP addresses.</summary>
/// <param name="Name">Interface name / alias (used as the netsh target).</param>
/// <param name="IpAddress">A routable IPv4 or IPv6 address on that interface.</param>
public readonly record struct NetworkInterfaceAddress(string Name, string IpAddress);

/// <summary>Result of attempting to change DNS servers.</summary>
/// <param name="Success">Whether the change was applied.</param>
/// <param name="Message">Human-readable detail (error text or confirmation).</param>
public readonly record struct DnsChangeResult(bool Success, string Message);

/// <summary>
/// Reads network interface / DNS state and changes DNS servers.
/// Maps the macOS NetworkUtilities + DNSManager onto Windows
/// (System.Net.NetworkInformation + netsh with UAC elevation).
/// </summary>
public interface INetworkService
{
    /// <summary>Up, non-loopback interfaces with their routable addresses.</summary>
    IReadOnlyList<NetworkInterfaceAddress> GetLocalInterfaceAddresses();

    /// <summary>Currently configured DNS resolver addresses on the active interface.</summary>
    IReadOnlyList<string> GetCurrentDnsResolvers();

    /// <summary>
    /// The name/alias of the default (gateway-bearing) interface, used as the
    /// target for DNS changes. Null if none can be determined.
    /// </summary>
    string? GetDefaultInterfaceName();

    /// <summary>
    /// Sets the DNS server on the given interface. Pass <see cref="SystemDefault"/>
    /// to revert to automatic (DHCP). May trigger a UAC elevation prompt.
    /// </summary>
    DnsChangeResult SetDns(string interfaceName, string dnsAddress);

    /// <summary>Sentinel meaning "revert to automatic / system default DNS".</summary>
    const string SystemDefault = "Empty";
}
