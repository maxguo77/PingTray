using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using PingTray.Core.Abstractions;
using PingTray.Core.Localization;

namespace PingTray.Platform;

/// <summary>
/// Windows implementation of <see cref="INetworkService"/>. Maps the macOS
/// NetworkUtilities + DNSManager onto System.Net.NetworkInformation (for reads)
/// and elevated <c>netsh</c> calls (for DNS changes).
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsNetworkService : INetworkService
{
    // ERROR_CANCELLED — returned when the user dismisses the UAC prompt.
    private const int ErrorCancelled = 1223;
    private const uint NoError = 0;

    // GetBestInterface uses the Windows routing table, including route and
    // interface metrics. A public IPv4 destination avoids selecting an
    // interface that only has a local route.
    private static readonly uint RouteProbeAddress =
        BitConverter.ToUInt32(IPAddress.Parse("1.1.1.1").GetAddressBytes());

    [DllImport("iphlpapi.dll")]
    private static extern uint GetBestInterface(uint destinationAddress, out uint bestInterfaceIndex);

    public IReadOnlyList<NetworkInterfaceAddress> GetLocalInterfaceAddresses()
    {
        var results = new List<NetworkInterfaceAddress>();

        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up ||
                nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
            {
                continue;
            }

            foreach (var unicast in nic.GetIPProperties().UnicastAddresses)
            {
                var ip = unicast.Address;
                if (IsRoutable(ip))
                {
                    results.Add(new NetworkInterfaceAddress(nic.Name, ip.ToString()));
                }
            }
        }

        return results;
    }

    public IReadOnlyList<string> GetCurrentDnsResolvers()
    {
        var nic = FindDefaultInterface();
        if (nic is not null)
        {
            var dns = nic.GetIPProperties().DnsAddresses
                .Where(a => a.AddressFamily == AddressFamily.InterNetwork ||
                            a.AddressFamily == AddressFamily.InterNetworkV6)
                .Select(a => a.ToString())
                .ToList();
            if (dns.Count > 0)
            {
                return dns;
            }
        }

        // Fall back to any up interface that has resolvers configured.
        foreach (var candidate in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (candidate.OperationalStatus != OperationalStatus.Up ||
                candidate.NetworkInterfaceType == NetworkInterfaceType.Loopback)
            {
                continue;
            }

            var dns = candidate.GetIPProperties().DnsAddresses.Select(a => a.ToString()).ToList();
            if (dns.Count > 0)
            {
                return dns;
            }
        }

        return Array.Empty<string>();
    }

    public string? GetDefaultInterfaceName() => FindDefaultInterface()?.Name;

    public DnsChangeResult SetDns(string interfaceName, string dnsAddress)
    {
        var revertToAutomatic = dnsAddress == INetworkService.SystemDefault;

        var arguments = revertToAutomatic
            ? new[] { "interface", "ipv4", "set", "dnsservers", $"name={interfaceName}", "source=dhcp" }
            : new[] { "interface", "ipv4", "set", "dnsservers", $"name={interfaceName}", "static", dnsAddress, "primary", "validate=no" };

        var psi = new ProcessStartInfo("netsh")
        {
            UseShellExecute = true,
            Verb = "runas", // triggers UAC elevation
            WindowStyle = ProcessWindowStyle.Hidden
        };
        foreach (var arg in arguments)
        {
            psi.ArgumentList.Add(arg);
        }

        try
        {
            using var process = Process.Start(psi);
            if (process is null)
            {
                return new DnsChangeResult(false, AppStrings.FailedStartNetsh);
            }

            process.WaitForExit();
            return process.ExitCode == 0
                ? new DnsChangeResult(true, AppStrings.DnsSettingsUpdated)
                : new DnsChangeResult(false, AppStrings.Format("NetshExitedCode", process.ExitCode));
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
        {
            return new DnsChangeResult(false, AppStrings.OperationCancelled);
        }
        catch (Exception ex)
        {
            return new DnsChangeResult(false, ex.Message);
        }
    }

    private static NetworkInterface? FindDefaultInterface()
    {
        var candidates = NetworkInterface.GetAllNetworkInterfaces()
            .Where(nic => nic.OperationalStatus == OperationalStatus.Up &&
                          nic.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .ToArray();

        if (GetBestInterface(RouteProbeAddress, out var bestIndex) == NoError)
        {
            foreach (var nic in candidates)
            {
                try
                {
                    if (nic.GetIPProperties().GetIPv4Properties()?.Index == bestIndex)
                    {
                        return nic;
                    }
                }
                catch (NetworkInformationException)
                {
                    // Ignore a transiently disappearing adapter and continue.
                }
            }
        }

        // Routing-table lookup can fail on an IPv6-only or transitioning
        // system. Fall back to a gateway-bearing interface rather than an
        // arbitrary up adapter.
        NetworkInterface? fallback = null;

        foreach (var nic in candidates)
        {
            var gateways = nic.GetIPProperties().GatewayAddresses
                .Where(g => g.Address is not null && !IsUnspecified(g.Address))
                .ToList();
            if (gateways.Count == 0)
            {
                continue;
            }

            // Prefer an interface with an IPv4 gateway (the typical default route).
            if (gateways.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork))
            {
                return nic;
            }

            fallback ??= nic;
        }

        return fallback;
    }

    private static bool IsRoutable(IPAddress ip)
    {
        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            var bytes = ip.GetAddressBytes();
            if (bytes is [0, 0, 0, 0])
            {
                return false;
            }

            // Exclude APIPA / link-local (169.254.0.0/16).
            return !(bytes[0] == 169 && bytes[1] == 254);
        }

        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
        {
            return !ip.IsIPv6LinkLocal && !IPAddress.IsLoopback(ip);
        }

        return false;
    }

    private static bool IsUnspecified(IPAddress ip) =>
        ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any);
}
