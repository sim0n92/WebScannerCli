using CookieScanner.Models;
using CookieScanner.Services;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Services;

public class PerformanceCollectorTests
{
    [Fact]
    public void AggregateResults_ShouldCalculateAverageScore()
    {
        var pages = new List<PerformancePageResult>
        {
            new() { Url = "https://example.com/1", Score = 80 },
            new() { Url = "https://example.com/2", Score = 60 },
            new() { Url = "https://example.com/3", Score = 100 }
        };

        var summary = PerformanceCollector.AggregateResults(pages);

        summary.AverageScore.Should().Be(80);
        summary.PagesAnalyzed.Should().Be(3);
    }

    [Fact]
    public void AggregateResults_ShouldCalculateMetricAverages()
    {
        var pages = new List<PerformancePageResult>
        {
            new()
            {
                Url = "https://example.com/1",
                Score = 80,
                Metrics = new WebVitalMetrics { LCP = 2000, CLS = 0.05, FCP = 1000 }
            },
            new()
            {
                Url = "https://example.com/2",
                Score = 60,
                Metrics = new WebVitalMetrics { LCP = 3000, CLS = 0.15, FCP = 2000 }
            }
        };

        var summary = PerformanceCollector.AggregateResults(pages);

        summary.CoreWebVitals.LCP.Average.Should().Be(2500);
        summary.CoreWebVitals.CLS.Average.Should().Be(0.1);
        summary.CoreWebVitals.FCP.Average.Should().Be(1500);
    }

    [Fact]
    public void AggregateResults_ShouldSetStatusFromAverage()
    {
        var pages = new List<PerformancePageResult>
        {
            new()
            {
                Url = "https://example.com/1",
                Score = 90,
                Metrics = new WebVitalMetrics { LCP = 2000 }  // good
            },
            new()
            {
                Url = "https://example.com/2",
                Score = 90,
                Metrics = new WebVitalMetrics { LCP = 2400 }  // good
            }
        };

        var summary = PerformanceCollector.AggregateResults(pages);

        summary.CoreWebVitals.LCP.Status.Should().Be("good");  // avg 2200 < 2500
    }

    [Fact]
    public void AggregateResults_WithEmptyList_ShouldReturnEmptySummary()
    {
        var pages = new List<PerformancePageResult>();

        var summary = PerformanceCollector.AggregateResults(pages);

        summary.AverageScore.Should().Be(0);
        summary.PagesAnalyzed.Should().Be(0);
    }
}
