using CookieScanner.Services;
using CookieScanner.Models;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Services;

public class SeoCrawlerServiceTests
{
    [Fact]
    public void AggregateResults_ShouldCalculateAverageScore()
    {
        var pages = new List<SeoPageResult>
        {
            new() { Url = "https://example.com/1", Score = 80 },
            new() { Url = "https://example.com/2", Score = 60 },
            new() { Url = "https://example.com/3", Score = 100 }
        };

        var summary = SeoCrawlerService.AggregateResults(pages);

        summary.AverageScore.Should().Be(80);
        summary.PagesScanned.Should().Be(3);
    }

    [Fact]
    public void AggregateResults_ShouldCountTopIssues()
    {
        var pages = new List<SeoPageResult>
        {
            new()
            {
                Url = "https://example.com/1",
                Score = 50,
                Issues = [
                    new SeoIssue { Code = "MISSING_TITLE", Severity = "error", Message = "Missing title" },
                    new SeoIssue { Code = "MISSING_H1", Severity = "error", Message = "Missing H1" }
                ]
            },
            new()
            {
                Url = "https://example.com/2",
                Score = 50,
                Issues = [
                    new SeoIssue { Code = "MISSING_TITLE", Severity = "error", Message = "Missing title" }
                ]
            }
        };

        var summary = SeoCrawlerService.AggregateResults(pages);

        summary.TopIssues.Should().HaveCountGreaterThan(0);
        var missingTitle = summary.TopIssues.First(i => i.Code == "MISSING_TITLE");
        missingTitle.Count.Should().Be(2);
        missingTitle.AffectedUrls.Should().HaveCount(2);
    }
}
