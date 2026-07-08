using PingTray.Core.Formatting;
using Xunit;

namespace PingTray.Core.Tests;

public class SparklineRendererTests
{
    [Fact]
    public void Empty_ReturnsEmptyString()
    {
        Assert.Equal("", SparklineRenderer.Render(Array.Empty<int>()));
    }

    [Fact]
    public void SingleValue_ReturnsLowestBlock()
    {
        Assert.Equal("▁", SparklineRenderer.Render(new[] { 42 }));
    }

    [Fact]
    public void IdenticalValues_AllLowestBlock()
    {
        var result = SparklineRenderer.Render(new[] { 50, 50, 50, 50 });
        Assert.Equal("▁▁▁▁", result);
    }

    [Fact]
    public void MinMaxExtremes_MapToFirstAndLastBlock()
    {
        var result = SparklineRenderer.Render(new[] { 0, 100 });
        Assert.Equal("▁█", result);
    }

    [Fact]
    public void CapsAtTwentyPoints()
    {
        var pings = Enumerable.Range(1, 50).ToArray();
        var result = SparklineRenderer.Render(pings);
        // Each block char is one UTF-16 code unit here, so length == point count.
        Assert.Equal(20, result.Length);
    }
}
