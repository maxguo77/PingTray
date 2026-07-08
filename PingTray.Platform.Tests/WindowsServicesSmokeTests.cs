using PingTray.Core.Models;
using PingTray.Platform;
using Xunit;

namespace PingTray.Platform.Tests;

public class WindowsSettingsServiceTests
{
    [Fact]
    public void SaveThenLoad_RoundTripsValues()
    {
        var path = Path.Combine(Path.GetTempPath(), $"pingtray_test_{Guid.NewGuid():N}.json");
        try
        {
            var service = new WindowsSettingsService(path);
            var settings = new AppSettings
            {
                PingHost = "https://example.com",
                PingInterval = 7.5,
                HighPingThreshold = 321,
                Language = AppLanguage.SimplifiedChinese,
                PacketLossMode = PacketLossMode.Active,
                CustomDnsServer = "1.1.1.1 Cloudflare"
            };

            service.Save(settings);
            Assert.Contains("\"Language\": \"SimplifiedChinese\"", File.ReadAllText(path));

            // A fresh instance forces a read from disk (bypassing the cache).
            var reloaded = new WindowsSettingsService(path).Load();
            Assert.Equal("https://example.com", reloaded.PingHost);
            Assert.Equal(7.5, reloaded.PingInterval);
            Assert.Equal(321, reloaded.HighPingThreshold);
            Assert.Equal(AppLanguage.SimplifiedChinese, reloaded.Language);
            Assert.Equal(PacketLossMode.Active, reloaded.PacketLossMode);
            Assert.Equal("1.1.1.1 Cloudflare", reloaded.CustomDnsServer);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        var path = Path.Combine(Path.GetTempPath(), $"pingtray_missing_{Guid.NewGuid():N}.json");
        var settings = new WindowsSettingsService(path).Load();

        Assert.Equal(AppSettings.DefaultPingHost, settings.PingHost);
        Assert.Equal(PacketLossMode.Passive, settings.PacketLossMode);
    }

    [Fact]
    public void Load_LegacyFileWithoutLanguage_PreservesValuesAndUsesAuto()
    {
        var path = Path.Combine(Path.GetTempPath(), $"pingtray_legacy_{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, """
                {
                  "PingHost": "https://legacy.example.com",
                  "PingInterval": 9.0
                }
                """);

            var settings = new WindowsSettingsService(path).Load();

            Assert.Equal("https://legacy.example.com", settings.PingHost);
            Assert.Equal(9.0, settings.PingInterval);
            Assert.Equal(AppLanguage.Auto, settings.Language);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("999")]
    [InlineData("\"Klingon\"")]
    public void Load_InvalidLanguage_FallsBackToAutoAndPreservesOtherValues(string languageJson)
    {
        var path = Path.Combine(Path.GetTempPath(), $"pingtray_language_{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(
                path,
                "{ \"PingHost\": \"https://example.com\", \"Language\": " + languageJson + " }");

            var settings = new WindowsSettingsService(path).Load();

            Assert.Equal("https://example.com", settings.PingHost);
            Assert.Equal(AppLanguage.Auto, settings.Language);
        }
        finally
        {
            File.Delete(path);
        }
    }
}

public class WindowsNetworkServiceTests
{
    [Fact]
    public void GetLocalInterfaceAddresses_DoesNotThrow()
    {
        var service = new WindowsNetworkService();
        var addresses = service.GetLocalInterfaceAddresses();
        Assert.NotNull(addresses); // environment-dependent; just a read-only smoke check
    }

    [Fact]
    public void GetCurrentDnsResolvers_DoesNotThrow()
    {
        var service = new WindowsNetworkService();
        var resolvers = service.GetCurrentDnsResolvers();
        Assert.NotNull(resolvers);
    }
}

public class SingleInstanceGuardTests
{
    [Fact]
    public void SecondGuardWithSameNameIsNotPrimary()
    {
        var name = $@"Local\PingTray.Tests.{Guid.NewGuid():N}";

        using var first = new SingleInstanceGuard(name);
        using var second = new SingleInstanceGuard(name);

        Assert.True(first.IsPrimary);
        Assert.False(second.IsPrimary);
    }
}
