using PingTray.Core.Abstractions;
using PingTray.Core.Models;
using PingTray.Core.Services;
using Xunit;

namespace PingTray.Core.Tests;

public class DnsAutoRevertControllerTests
{
    [Fact]
    public void Bad_WithRevertDisabled_DoesNothing()
    {
        var net = new FakeNetworkService();
        var settings = new FakeSettingsService(new AppSettings { RevertDnsOnCaptivePortal = false });
        var controller = new DnsAutoRevertController(net, settings);

        controller.HandleStatus(PingStatus.Bad);

        Assert.Empty(net.DnsChanges);
    }

    [Fact]
    public void Bad_WithRevertEnabled_SetsSystemDefaultOnce()
    {
        var net = new FakeNetworkService();
        var settings = new FakeSettingsService(new AppSettings
        {
            RevertDnsOnCaptivePortal = true,
            LastCustomDns = "1.1.1.1"
        });
        var controller = new DnsAutoRevertController(net, settings);

        controller.HandleStatus(PingStatus.Bad);
        controller.HandleStatus(PingStatus.Bad); // second time should be a no-op

        Assert.Single(net.DnsChanges);
        Assert.Equal((net.DefaultInterface, INetworkService.SystemDefault), net.DnsChanges[0]);
    }

    [Fact]
    public void Recovery_RestoresCustomDnsWhenEnabled()
    {
        var net = new FakeNetworkService();
        var settings = new FakeSettingsService(new AppSettings
        {
            RevertDnsOnCaptivePortal = true,
            RestoreCustomDnsAfterCaptive = true,
            LastCustomDns = "1.1.1.1"
        });
        var controller = new DnsAutoRevertController(net, settings);

        controller.HandleStatus(PingStatus.Bad);   // reverts to system default
        controller.HandleStatus(PingStatus.Good);  // restores 1.1.1.1

        Assert.Equal(2, net.DnsChanges.Count);
        Assert.Equal(INetworkService.SystemDefault, net.DnsChanges[0].Dns);
        Assert.Equal("1.1.1.1", net.DnsChanges[1].Dns);
    }

    [Fact]
    public void Recovery_WithoutRestoreOption_DoesNotReapplyCustomDns()
    {
        var net = new FakeNetworkService();
        var settings = new FakeSettingsService(new AppSettings
        {
            RevertDnsOnCaptivePortal = true,
            RestoreCustomDnsAfterCaptive = false,
            LastCustomDns = "1.1.1.1"
        });
        var controller = new DnsAutoRevertController(net, settings);

        controller.HandleStatus(PingStatus.Bad);
        controller.HandleStatus(PingStatus.Good);

        Assert.Single(net.DnsChanges); // only the revert, no restore
    }

    [Fact]
    public void FailedRevert_DoesNotMarkDnsAsRevertedOrRetryEveryPing()
    {
        var net = new FakeNetworkService();
        net.DnsResults.Enqueue(new DnsChangeResult(false, "cancelled"));
        var settings = new FakeSettingsService(new AppSettings
        {
            RevertDnsOnCaptivePortal = true,
            RestoreCustomDnsAfterCaptive = true,
            LastCustomDns = "1.1.1.1"
        });
        var controller = new DnsAutoRevertController(net, settings);

        var failure = controller.HandleStatus(PingStatus.Bad);
        var repeatedBad = controller.HandleStatus(PingStatus.Bad);
        var recovery = controller.HandleStatus(PingStatus.Good);

        Assert.False(failure?.Success);
        Assert.Null(repeatedBad);
        Assert.Null(recovery);
        Assert.Single(net.DnsChanges);
    }

    [Fact]
    public void FailedRestore_KeepsStateAndRetriesAfterNextTransition()
    {
        var net = new FakeNetworkService();
        net.DnsResults.Enqueue(new DnsChangeResult(true, "reverted"));
        net.DnsResults.Enqueue(new DnsChangeResult(false, "cancelled"));
        net.DnsResults.Enqueue(new DnsChangeResult(true, "restored"));
        var settings = new FakeSettingsService(new AppSettings
        {
            RevertDnsOnCaptivePortal = true,
            RestoreCustomDnsAfterCaptive = true,
            LastCustomDns = "1.1.1.1"
        });
        var controller = new DnsAutoRevertController(net, settings);

        controller.HandleStatus(PingStatus.Bad);
        var failedRestore = controller.HandleStatus(PingStatus.Good);
        Assert.Null(controller.HandleStatus(PingStatus.Good));

        controller.HandleStatus(PingStatus.Bad);
        var retriedRestore = controller.HandleStatus(PingStatus.Good);

        Assert.False(failedRestore?.Success);
        Assert.True(retriedRestore?.Success);
        Assert.Equal(3, net.DnsChanges.Count);
    }
}
