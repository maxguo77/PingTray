using PingTray.Core.Abstractions;
using PingTray.Core.Models;

namespace PingTray.Presentation.Tests;

internal sealed class FakeSettingsService : ISettingsService
{
    private AppSettings _settings;

    public FakeSettingsService(AppSettings? settings = null)
    {
        _settings = settings ?? new AppSettings();
    }

    public AppSettings Load() => _settings.Clone();
    public void Save(AppSettings settings) => _settings = settings.Clone();
}

internal sealed class FakeNetworkService : INetworkService
{
    public string? DefaultInterface { get; set; } = "Ethernet";
    public DnsChangeResult DnsResult { get; set; } = new(true, "ok");
    public List<(string Interface, string Dns)> DnsChanges { get; } = new();

    public IReadOnlyList<NetworkInterfaceAddress> GetLocalInterfaceAddresses() =>
        Array.Empty<NetworkInterfaceAddress>();

    public IReadOnlyList<string> GetCurrentDnsResolvers() => Array.Empty<string>();
    public string? GetDefaultInterfaceName() => DefaultInterface;

    public DnsChangeResult SetDns(string interfaceName, string dnsAddress)
    {
        DnsChanges.Add((interfaceName, dnsAddress));
        return DnsResult;
    }
}
