using PingTray.Core.Services;
using Xunit;

namespace PingTray.Core.Tests;

public class DnsCatalogTests
{
    [Theory]
    [InlineData("1.1.1.1", "Cloudflare")]
    [InlineData("8.8.8.8", "Google")]
    [InlineData("9.9.9.9", "Quad9")]
    [InlineData("114.114.114.114", "114DNS")]
    public void DisplayName_KnownServers(string ip, string expected)
    {
        Assert.Equal(expected, DnsCatalog.DisplayName(ip, ""));
    }

    [Fact]
    public void DisplayName_UnknownReturnsIp()
    {
        Assert.Equal("192.168.1.1", DnsCatalog.DisplayName("192.168.1.1", ""));
    }

    [Fact]
    public void DisplayName_CustomWithNameMatches()
    {
        Assert.Equal("Home Router", DnsCatalog.DisplayName("192.168.1.1", "192.168.1.1 Home Router"));
    }

    [Fact]
    public void DisplayName_CustomIpOnlyWrapsInCustom()
    {
        Assert.Equal("Custom (10.0.0.1)", DnsCatalog.DisplayName("10.0.0.1", "10.0.0.1"));
    }

    [Fact]
    public void GetCustomDnsIp_NullWhenEmpty()
    {
        Assert.Null(DnsCatalog.GetCustomDnsIp(""));
    }

    [Fact]
    public void GetCustomDnsIp_ExtractsIpFromNamedEntry()
    {
        Assert.Equal("8.8.8.8", DnsCatalog.GetCustomDnsIp("8.8.8.8 Google"));
    }

    [Fact]
    public void BuildMenuOptions_PinsSystemDefaultAndDnscryptFirst()
    {
        var options = DnsCatalog.BuildMenuOptions("");
        Assert.Null(options[0].Address);                  // System Default
        Assert.Equal("127.0.0.1", options[1].Address);    // dnscrypt-proxy
    }

    [Fact]
    public void BuildMenuOptions_AppendsCustomEntry()
    {
        var options = DnsCatalog.BuildMenuOptions("10.0.0.1 MyServer");
        Assert.Contains(options, o => o.Address == "10.0.0.1");
    }
}
