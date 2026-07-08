using System.Net;
using PingTray.Core.Abstractions;
using PingTray.Core.Models;

namespace PingTray.Core.Tests;

/// <summary>In-memory settings store for tests.</summary>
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

/// <summary>
/// HttpMessageHandler whose response is decided by a supplied delegate, so ping
/// success / failure / captive-portal can be simulated deterministically.
/// </summary>
internal sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

    public int CallCount { get; private set; }

    public FakeHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        _responder = responder;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        CallCount++;
        return Task.FromResult(_responder(request));
    }
}

/// <summary>Records DNS changes; reports a configurable default interface.</summary>
internal sealed class FakeNetworkService : INetworkService
{
    public string? DefaultInterface { get; set; } = "Ethernet";
    public List<(string Interface, string Dns)> DnsChanges { get; } = new();
    public Queue<DnsChangeResult> DnsResults { get; } = new();

    public IReadOnlyList<NetworkInterfaceAddress> GetLocalInterfaceAddresses() =>
        Array.Empty<NetworkInterfaceAddress>();

    public IReadOnlyList<string> GetCurrentDnsResolvers() => Array.Empty<string>();

    public string? GetDefaultInterfaceName() => DefaultInterface;

    public DnsChangeResult SetDns(string interfaceName, string dnsAddress)
    {
        DnsChanges.Add((interfaceName, dnsAddress));
        return DnsResults.Count > 0
            ? DnsResults.Dequeue()
            : new DnsChangeResult(true, "ok");
    }
}
