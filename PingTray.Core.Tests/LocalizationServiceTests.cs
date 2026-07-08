using System.Collections;
using System.Globalization;
using System.Resources;
using PingTray.Core.Localization;
using PingTray.Core.Models;
using Xunit;

namespace PingTray.Core.Tests;

public class LocalizationServiceTests
{
    [Theory]
    [InlineData("zh-CN", "zh-CN")]
    [InlineData("zh-SG", "zh-CN")]
    [InlineData("zh-Hans", "zh-CN")]
    [InlineData("zh-Hans-CN", "zh-CN")]
    [InlineData("zh-TW", "en")]
    [InlineData("fr-FR", "en")]
    public void Auto_MapsWindowsUiCulture(string systemCulture, string expected)
    {
        var resolved = LocalizationService.ResolveCulture(
            AppLanguage.Auto,
            CultureInfo.GetCultureInfo(systemCulture));

        Assert.Equal(expected, resolved.Name);
    }

    [Fact]
    public void ManualLanguage_OverridesWindowsUiCulture()
    {
        Assert.Equal(
            "en",
            LocalizationService.ResolveCulture(
                AppLanguage.English,
                CultureInfo.GetCultureInfo("zh-CN")).Name);
        Assert.Equal(
            "zh-CN",
            LocalizationService.ResolveCulture(
                AppLanguage.SimplifiedChinese,
                CultureInfo.GetCultureInfo("en-US")).Name);
    }

    [Fact]
    public void Resources_HaveMatchingNonEmptyKeys()
    {
        var manager = new ResourceManager(
            "PingTray.Core.Resources.Strings",
            typeof(AppStrings).Assembly);
        var english = ReadResourceSet(manager, CultureInfo.InvariantCulture);
        var chinese = ReadResourceSet(manager, CultureInfo.GetCultureInfo("zh-CN"));

        Assert.NotEmpty(english);
        Assert.Equal(english.Keys.Order(), chinese.Keys.Order());
        Assert.All(english.Values, value => Assert.False(string.IsNullOrWhiteSpace(value)));
        Assert.All(chinese.Values, value => Assert.False(string.IsNullOrWhiteSpace(value)));
    }

    private static Dictionary<string, string> ReadResourceSet(
        ResourceManager manager,
        CultureInfo culture)
    {
        var set = manager.GetResourceSet(culture, createIfNotExists: true, tryParents: false);
        Assert.NotNull(set);

        return set.Cast<DictionaryEntry>().ToDictionary(
            entry => Assert.IsType<string>(entry.Key),
            entry => Assert.IsType<string>(entry.Value));
    }
}
