using CookieScanner.Models;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Models;

public class PerformanceModelsTests
{
    [Fact]
    public void WebVitalMetrics_ShouldStoreAllMetrics()
    {
        var metrics = new WebVitalMetrics
        {
            LCP = 2500,
            CLS = 0.1,
            FCP = 1200,
            TTFB = 300,
            TBT = 150,
            INP = 200
        };

        metrics.LCP.Should().Be(2500);
        metrics.CLS.Should().Be(0.1);
        metrics.TBT.Should().Be(150);
    }

    [Fact]
    public void PerformancePageResult_ShouldHaveUrlAndScore()
    {
        var page = new PerformancePageResult
        {
            Url = "https://example.com",
            Score = 85
        };

        page.Url.Should().Be("https://example.com");
        page.Score.Should().Be(85);
    }

    [Fact]
    public void ResourceMetrics_ShouldTrackSizes()
    {
        var resources = new ResourceMetrics
        {
            TotalRequests = 45,
            TotalSize = 1500000,
            JsSize = 800000,
            CssSize = 100000,
            ImageSize = 500000,
            FontSize = 50000,
            OtherSize = 50000
        };

        resources.TotalRequests.Should().Be(45);
        resources.TotalSize.Should().Be(1500000);
    }

    [Theory]
    [InlineData(2500, "good")]        // LCP <= 2500ms
    [InlineData(4000, "needs-improvement")]  // 2500 < LCP <= 4000
    [InlineData(5000, "poor")]        // LCP > 4000
    public void LcpStatus_ShouldReflectThresholds(double lcp, string expectedStatus)
    {
        var status = WebVitalMetrics.GetLcpStatus(lcp);
        status.Should().Be(expectedStatus);
    }

    [Theory]
    [InlineData(0.1, "good")]         // CLS <= 0.1
    [InlineData(0.25, "needs-improvement")]  // 0.1 < CLS <= 0.25
    [InlineData(0.5, "poor")]         // CLS > 0.25
    public void ClsStatus_ShouldReflectThresholds(double cls, string expectedStatus)
    {
        var status = WebVitalMetrics.GetClsStatus(cls);
        status.Should().Be(expectedStatus);
    }

    [Theory]
    [InlineData(200, "good")]         // INP <= 200ms
    [InlineData(500, "needs-improvement")]  // 200 < INP <= 500
    [InlineData(800, "poor")]         // INP > 500
    public void InpStatus_ShouldReflectThresholds(double inp, string expectedStatus)
    {
        var status = WebVitalMetrics.GetInpStatus(inp);
        status.Should().Be(expectedStatus);
    }
}
