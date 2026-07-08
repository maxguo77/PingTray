using PingTray.Core.Localization;
using PingTray.Core.Models;
using PingTray.Presentation.ViewModels;
using Xunit;

namespace PingTray.Presentation.Tests;

public class PreferencesViewModelTests
{
    [Theory]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("-Infinity")]
    public void Save_RejectsNonFiniteNumbers(string value)
    {
        var store = new FakeSettingsService();
        var vm = new PreferencesViewModel(store) { PingInterval = value };

        var error = vm.Save();

        Assert.NotNull(error);
        Assert.Equal(5.0, store.Load().PingInterval);
    }

    [Theory]
    [InlineData("ftp://example.com")]
    [InlineData("file:///C:/Windows")]
    public void Save_RejectsUnsupportedUrlSchemes(string host)
    {
        var store = new FakeSettingsService();
        var vm = new PreferencesViewModel(store) { PingHost = host };

        var error = vm.Save();

        Assert.NotNull(error);
        Assert.Equal("https://www.google.com", store.Load().PingHost);
    }

    [Theory]
    [InlineData("http://example.com")]
    [InlineData("https://example.com/path")]
    public void Save_AcceptsHttpAndHttpsUrls(string host)
    {
        var store = new FakeSettingsService();
        var vm = new PreferencesViewModel(store) { PingHost = host };

        var error = vm.Save();

        Assert.Null(error);
        Assert.Equal(host, store.Load().PingHost);
    }

    [Fact]
    public void Save_PersistsSelectedLanguage()
    {
        var store = new FakeSettingsService();
        var vm = new PreferencesViewModel(store)
        {
            SelectedLanguage = AppLanguage.SimplifiedChinese
        };

        var error = vm.Save();

        Assert.Null(error);
        Assert.Equal(AppLanguage.SimplifiedChinese, store.Load().Language);
    }

    [Fact]
    public void ValidationErrors_UseEffectiveLanguage()
    {
        LocalizationService.Apply(AppLanguage.SimplifiedChinese);
        try
        {
            var vm = new PreferencesViewModel(new FakeSettingsService()) { PingInterval = "NaN" };

            var error = vm.Save();

            Assert.Equal("Ping 间隔无效", error?.Title);
        }
        finally
        {
            LocalizationService.Apply(AppLanguage.English);
        }
    }
}
