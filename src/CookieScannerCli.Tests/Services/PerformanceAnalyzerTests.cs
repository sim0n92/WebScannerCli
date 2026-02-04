using CookieScanner.Models;
using CookieScanner.Services;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Services;

public class PerformanceAnalyzerTests
{
    [Fact]
    public void CalculateScore_WithAllGood_ShouldReturn100()
    {
        var metrics = new WebVitalMetrics
        {
            LCP = 2000,   // good
            CLS = 0.05,   // good
            FCP = 1500,   // good
            TTFB = 500,   // good
            TBT = 100,    // good
            INP = 150     // good
        };

        var score = PerformanceAnalyzer.CalculateScore(metrics);
        score.Should().Be(100);
    }

    [Fact]
    public void CalculateScore_WithAllPoor_ShouldReturnLowScore()
    {
        var metrics = new WebVitalMetrics
        {
            LCP = 6000,   // poor
            CLS = 0.5,    // poor
            FCP = 5000,   // poor
            TTFB = 3000,  // poor
            TBT = 1000,   // poor
            INP = 800     // poor
        };

        var score = PerformanceAnalyzer.CalculateScore(metrics);
        score.Should().BeLessThan(30);
    }

    [Fact]
    public void CalculateScore_WithMixedMetrics_ShouldReturnMediumScore()
    {
        var metrics = new WebVitalMetrics
        {
            LCP = 3000,   // needs-improvement
            CLS = 0.15,   // needs-improvement
            FCP = 2000,   // needs-improvement
            TTFB = 1000,  // needs-improvement
            TBT = 400,    // needs-improvement
            INP = 350     // needs-improvement
        };

        var score = PerformanceAnalyzer.CalculateScore(metrics);
        score.Should().BeInRange(40, 70);
    }

    [Fact]
    public void CollectIssues_WithSlowLcp_ShouldAddWarning()
    {
        var metrics = new WebVitalMetrics { LCP = 3500 };
        var issues = PerformanceAnalyzer.CollectIssues(metrics, new ResourceMetrics());

        issues.Should().Contain(i => i.Code == "SLOW_LCP" && i.Severity == "warning");
    }

    [Fact]
    public void CollectIssues_WithPoorLcp_ShouldAddError()
    {
        var metrics = new WebVitalMetrics { LCP = 5000 };
        var issues = PerformanceAnalyzer.CollectIssues(metrics, new ResourceMetrics());

        issues.Should().Contain(i => i.Code == "SLOW_LCP" && i.Severity == "error");
    }

    [Fact]
    public void CollectIssues_WithHighCls_ShouldAddWarning()
    {
        var metrics = new WebVitalMetrics { CLS = 0.2 };
        var issues = PerformanceAnalyzer.CollectIssues(metrics, new ResourceMetrics());

        issues.Should().Contain(i => i.Code == "HIGH_CLS");
    }

    [Fact]
    public void CollectIssues_WithLargeJs_ShouldAddWarning()
    {
        var resources = new ResourceMetrics { JsSize = 1_500_000 };  // 1.5MB
        var issues = PerformanceAnalyzer.CollectIssues(new WebVitalMetrics(), resources);

        issues.Should().Contain(i => i.Code == "LARGE_JS");
    }

    [Fact]
    public void CollectIssues_WithManyRequests_ShouldAddWarning()
    {
        var resources = new ResourceMetrics { TotalRequests = 120 };
        var issues = PerformanceAnalyzer.CollectIssues(new WebVitalMetrics(), resources);

        issues.Should().Contain(i => i.Code == "TOO_MANY_REQUESTS");
    }

    [Fact]
    public void GetWebVitalsScript_ShouldReturnValidJavaScript()
    {
        var script = PerformanceAnalyzer.GetWebVitalsScript;

        script.Should().NotBeNullOrEmpty();
        script.Should().Contain("PerformanceObserver");
        script.Should().Contain("largest-contentful-paint");
        script.Should().Contain("layout-shift");
    }

    [Fact]
    public void GetResourceMetricsScript_ShouldReturnValidJavaScript()
    {
        var script = PerformanceAnalyzer.GetResourceMetricsScript;

        script.Should().NotBeNullOrEmpty();
        script.Should().Contain("getEntriesByType");
        script.Should().Contain("resource");
    }
}
