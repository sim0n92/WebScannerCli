using CookieScanner.Models;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Models;

public class SeoModelsTests
{
    [Fact]
    public void SeoPageResult_ShouldHaveUrlAndScore()
    {
        var page = new SeoPageResult
        {
            Url = "https://example.com/page",
            Score = 85
        };

        page.Url.Should().Be("https://example.com/page");
        page.Score.Should().Be(85);
    }

    [Fact]
    public void SeoSummary_ShouldAggregateScores()
    {
        var summary = new SeoSummary
        {
            AverageScore = 75,
            PagesScanned = 42,
            PagesWithErrors = 5
        };

        summary.AverageScore.Should().Be(75);
        summary.PagesScanned.Should().Be(42);
    }

    [Fact]
    public void SeoIssue_ShouldStoreSeverityCodeMessage()
    {
        var issue = new SeoIssue
        {
            Severity = "error",
            Code = "MISSING_TITLE",
            Message = "Page is missing title tag"
        };

        issue.Severity.Should().Be("error");
        issue.Code.Should().Be("MISSING_TITLE");
    }

    [Theory]
    [InlineData(0, "error")]
    [InlineData(49, "warning")]
    [InlineData(50, "ok")]
    [InlineData(60, "ok")]
    [InlineData(61, "warning")]
    public void TitleInfo_Status_ShouldReflectLength(int length, string expectedStatus)
    {
        var info = new TitleInfo { Value = new string('a', length), Length = length };
        info.UpdateStatus();

        info.Status.Should().Be(expectedStatus);
    }
}
