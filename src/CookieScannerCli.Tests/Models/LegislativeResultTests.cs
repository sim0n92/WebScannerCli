using CookieScanner.Models;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Models;

public class LegislativeResultTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    [InlineData(100)]
    public void ComplianceScore_ValidValues_ShouldBeAccepted(int score)
    {
        var result = new LegislativeResult { ComplianceScore = score };
        result.ComplianceScore.Should().Be(score);
    }

    [Fact]
    public void LegislativeResult_DefaultValues_ShouldBeEmpty()
    {
        var result = new LegislativeResult();

        result.ComplianceScore.Should().Be(0);
        result.PrivacyPolicy.Should().BeNull();
        result.CookiePolicy.Should().BeNull();
        result.ConsentBannerIssues.Should().BeEmpty();
        result.Recommendations.Should().BeEmpty();
    }

    [Fact]
    public void PolicyInfo_WhenNotFound_ShouldHaveNullUrl()
    {
        var policy = new PolicyInfo { Found = false };

        policy.Found.Should().BeFalse();
        policy.Url.Should().BeNull();
        policy.Issues.Should().BeEmpty();
    }

    [Fact]
    public void PolicyInfo_WhenFound_ShouldHaveUrl()
    {
        var policy = new PolicyInfo
        {
            Found = true,
            Url = "https://example.com/privacy"
        };

        policy.Found.Should().BeTrue();
        policy.Url.Should().Be("https://example.com/privacy");
    }

    [Fact]
    public void ComplianceIssue_ShouldHaveAllRequiredFields()
    {
        var issue = new ComplianceIssue
        {
            Code = "PP_MISSING_RETENTION",
            Severity = "high",
            Message = "Missing data retention period"
        };

        issue.Code.Should().Be("PP_MISSING_RETENTION");
        issue.Severity.Should().Be("high");
        issue.Message.Should().Be("Missing data retention period");
    }

    [Theory]
    [InlineData("critical")]
    [InlineData("high")]
    [InlineData("medium")]
    [InlineData("low")]
    public void ComplianceIssue_Severity_ShouldAcceptValidValues(string severity)
    {
        var issue = new ComplianceIssue
        {
            Code = "TEST",
            Severity = severity,
            Message = "Test"
        };

        issue.Severity.Should().Be(severity);
    }
}
