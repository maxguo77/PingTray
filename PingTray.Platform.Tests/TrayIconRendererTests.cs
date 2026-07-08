using PingTray.Core.Models;
using PingTray.Platform;
using Xunit;

namespace PingTray.Platform.Tests;

public class TrayIconRendererTests
{
    public static IEnumerable<object[]> AllCombinations()
    {
        foreach (PingStatus status in Enum.GetValues<PingStatus>())
        {
            foreach (LossLevel level in Enum.GetValues<LossLevel>())
            {
                yield return new object[] { status, level };
            }
        }
    }

    [Theory]
    [MemberData(nameof(AllCombinations))]
    public void RenderBitmap_ProducesExpectedSize(PingStatus status, LossLevel level)
    {
        var renderer = new TrayIconRenderer();
        using var bitmap = renderer.RenderBitmap(42, level, status, hasEnoughLossSamples: true);

        Assert.Equal(32, bitmap.Width);
        Assert.Equal(32, bitmap.Height);
    }

    [Fact]
    public void Render_ReturnsDisposableIcon()
    {
        var renderer = new TrayIconRenderer();
        using var icon = renderer.Render(null, LossLevel.Good, PingStatus.Bad, hasEnoughLossSamples: false);

        Assert.NotNull(icon);
        Assert.True(icon.Width > 0);
    }
}
