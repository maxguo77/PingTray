using PingTray.Core.Abstractions;
using PingTray.Core.Localization;
using PingTray.Core.Models;
using PingTray.Core.Services;
using PingTray.Presentation.ViewModels;
using Xunit;

namespace PingTray.Presentation.Tests;

public class TrayViewModelTests
{
    [Fact]
    public void ApplyDns_FailureDoesNotPersistSelection()
    {
        var settings = new FakeSettingsService(new AppSettings { LastCustomDns = "8.8.8.8" });
        var network = new FakeNetworkService
        {
            DnsResult = new DnsChangeResult(false, "cancelled")
        };
        using var http = new HttpClient();
        using var manager = new PingManager(http, settings);
        var dnsRevert = new DnsAutoRevertController(network, settings);
        using var vm = new TrayViewModel(manager, settings, network, dnsRevert, action => action());

        vm.ApplyDns("1.1.1.1");

        Assert.Equal("8.8.8.8", settings.Load().LastCustomDns);
    }

    [Fact]
    public void ApplyDns_SuccessPersistsSelection()
    {
        var settings = new FakeSettingsService();
        var network = new FakeNetworkService();
        using var http = new HttpClient();
        using var manager = new PingManager(http, settings);
        var dnsRevert = new DnsAutoRevertController(network, settings);
        using var vm = new TrayViewModel(manager, settings, network, dnsRevert, action => action());

        vm.ApplyDns("1.1.1.1");

        Assert.Equal("1.1.1.1", settings.Load().LastCustomDns);
    }

    [Fact]
    public void RefreshLocalization_ImmediatelyRetranslatesCurrentState()
    {
        LocalizationService.Apply(AppLanguage.English);
        var settings = new FakeSettingsService();
        var network = new FakeNetworkService();
        using var http = new HttpClient();
        using var manager = new PingManager(http, settings);
        var dnsRevert = new DnsAutoRevertController(network, settings);
        using var vm = new TrayViewModel(manager, settings, network, dnsRevert, action => action());

        Assert.Contains("Loss: Collecting", vm.ToolTipText);

        LocalizationService.Apply(AppLanguage.SimplifiedChinese);
        try
        {
            vm.RefreshLocalization();

            Assert.Equal("检测中…", vm.HeadlineText);
            Assert.Contains("丢包：采集中", vm.ToolTipText);
        }
        finally
        {
            LocalizationService.Apply(AppLanguage.English);
        }
    }

    [Fact]
    public async Task RefreshLocalization_RetranslatesLatestProbeWithoutWaitingForAnotherProbe()
    {
        LocalizationService.Apply(AppLanguage.English);
        var settings = new FakeSettingsService();
        var network = new FakeNetworkService();
        using var http = new HttpClient(new SuccessfulHttpHandler());
        using var manager = new PingManager(http, settings);
        var dnsRevert = new DnsAutoRevertController(network, settings);
        using var vm = new TrayViewModel(manager, settings, network, dnsRevert, action => action());
        var received = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        manager.PingResultReceived += _ => received.TrySetResult();

        manager.Start();
        var completed = await Task.WhenAny(received.Task, Task.Delay(TimeSpan.FromSeconds(5)));
        Assert.Same(received.Task, completed);
        Assert.StartsWith("Ping: ", vm.HeadlineText);

        LocalizationService.Apply(AppLanguage.SimplifiedChinese);
        try
        {
            vm.RefreshLocalization();

            Assert.StartsWith("延迟：", vm.HeadlineText);
        }
        finally
        {
            LocalizationService.Apply(AppLanguage.English);
        }
    }

    private sealed class SuccessfulHttpHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
    }
}
