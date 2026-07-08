using System.Net;
using PingTray.Core.Models;
using PingTray.Core.Services;
using Xunit;

namespace PingTray.Core.Tests;

public class PingManagerTests
{
    private static PingManager CreateManager(
        Func<HttpRequestMessage, HttpResponseMessage>? responder = null,
        AppSettings? settings = null)
    {
        responder ??= _ => new HttpResponseMessage(HttpStatusCode.OK);
        var handler = new FakeHttpMessageHandler(responder);
        var http = new HttpClient(handler);
        return new PingManager(http, new FakeSettingsService(settings));
    }

    [Fact]
    public void Defaults_LoadedFromSettings()
    {
        using var manager = CreateManager();
        Assert.Equal(PacketLossMode.Passive, manager.CurrentMode);
        Assert.Equal(50, manager.PacketLossWindowSize);
        Assert.Equal(200, manager.HighPingThreshold);
        Assert.Equal("www.google.com", manager.CurrentHost);
    }

    [Fact]
    public void HighPingThreshold_ClampsToAtLeastOne()
    {
        using var manager = CreateManager();
        manager.HighPingThreshold = 0;
        Assert.Equal(1, manager.HighPingThreshold);
    }

    [Fact]
    public void ReloadSettings_AppliesNewWindowSize()
    {
        var settings = new FakeSettingsService(new AppSettings { PacketLossWindowSize = 120 });
        using var manager = new PingManager(new HttpClient(new FakeHttpMessageHandler(_ => new(HttpStatusCode.OK))), settings);
        Assert.Equal(120, manager.PacketLossWindowSize);
    }

    [Fact]
    public void ModeChange_ResetsLossTracker()
    {
        var store = new FakeSettingsService(new AppSettings { PacketLossMode = PacketLossMode.Passive });
        using var manager = new PingManager(new HttpClient(new FakeHttpMessageHandler(_ => new(HttpStatusCode.OK))), store);

        manager.LossTracker.Record(false);
        manager.LossTracker.Record(true);
        Assert.Equal(2, manager.GetLossSnapshot().SampleCount);

        store.Save(new AppSettings { PacketLossMode = PacketLossMode.Active });
        manager.ReloadSettings(restartIfRunning: false);

        Assert.Equal(0, manager.GetLossSnapshot().SampleCount);
    }

    [Fact]
    public async Task SuccessfulProbe_RaisesGoodOrWarning()
    {
        using var manager = CreateManager(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var result = await WaitForFirstResult(manager);

        Assert.True(result.Success);
        Assert.True(result.Status is PingStatus.Good or PingStatus.Warning);
        Assert.StartsWith("Ping:", result.Message);
    }

    [Fact]
    public async Task FailureWithNon204Captive_RaisesCaptivePortal()
    {
        using var manager = CreateManager(Responder);
        var result = await WaitForFirstResult(manager);

        Assert.Equal(PingStatus.CaptivePortal, result.Status);
        Assert.False(result.IsCountable);

        static HttpResponseMessage Responder(HttpRequestMessage request)
        {
            // Ping HEAD fails; captive probe answers 200 (not 204) -> portal.
            if (request.Method == HttpMethod.Head)
            {
                throw new HttpRequestException("no route");
            }

            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }

    [Fact]
    public async Task FailureWith204Captive_RaisesBad()
    {
        using var manager = CreateManager(Responder);
        var result = await WaitForFirstResult(manager);

        Assert.Equal(PingStatus.Bad, result.Status);
        Assert.True(result.IsCountable);
        Assert.Contains("No Network", result.Message);
        Assert.NotNull(result.OutageDurationSeconds);

        static HttpResponseMessage Responder(HttpRequestMessage request)
        {
            if (request.Method == HttpMethod.Head)
            {
                throw new HttpRequestException("no route");
            }

            return new HttpResponseMessage(HttpStatusCode.NoContent); // 204 -> genuine outage
        }
    }

    private static async Task<PingResult> WaitForFirstResult(PingManager manager)
    {
        var tcs = new TaskCompletionSource<PingResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        manager.PingResultReceived += r => tcs.TrySetResult(r);

        manager.Start();
        try
        {
            var completed = await Task.WhenAny(tcs.Task, Task.Delay(TimeSpan.FromSeconds(5)));
            Assert.True(completed == tcs.Task, "Timed out waiting for ping result");
            return await tcs.Task;
        }
        finally
        {
            manager.Stop();
        }
    }
}
