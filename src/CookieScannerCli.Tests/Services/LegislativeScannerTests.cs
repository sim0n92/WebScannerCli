using CookieScanner.Models;
using CookieScanner.Services;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Services;

public class LegislativeScannerTests
{
    [Fact]
    public void Constructor_WithEmptyApiKey_ShouldThrow()
    {
        var act = () => new LegislativeScanner("");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_WithValidApiKey_ShouldSucceed()
    {
        var scanner = new LegislativeScanner("test-api-key");

        scanner.Should().NotBeNull();
    }

    [Fact]
    public void MapCookiesToDetectedCookies_ShouldConvertCorrectly()
    {
        var cookies = new List<CookieInfo>
        {
            new() { Name = "_ga", Category = "analytics", Domain = ".example.com", Path = "/", Value = "test" },
            new() { Name = "session", Category = "necessary", Domain = "example.com", Path = "/", Value = "abc" }
        };

        var result = LegislativeScanner.MapCookiesToDetectedCookies(cookies);

        result.Should().HaveCount(2);
        result[0].Name.Should().Be("_ga");
        result[0].Category.Should().Be("analytics");
        result[1].Name.Should().Be("session");
        result[1].Category.Should().Be("necessary");
    }

    [Fact]
    public void MapConsentBannerToData_WithBanner_ShouldConvertCorrectly()
    {
        var banner = new ConsentBannerInfo
        {
            Detected = true,
            Type = "explicit",
            BlocksBeforeConsent = true
        };

        var result = LegislativeScanner.MapConsentBannerToData(banner);

        result.Detected.Should().BeTrue();
        result.BlocksBeforeConsent.Should().BeTrue();
    }

    [Fact]
    public void MapConsentBannerToData_WithNull_ShouldReturnNotDetected()
    {
        var result = LegislativeScanner.MapConsentBannerToData(null);

        result.Detected.Should().BeFalse();
        result.HasRejectButton.Should().BeFalse();
        result.BlocksBeforeConsent.Should().BeFalse();
    }

    [Fact]
    public void MapToLegislativeResult_ShouldConvertCorrectly()
    {
        var response = new AnalyzeComplianceResponse
        {
            ComplianceScore = 75,
            PrivacyPolicy = new PolicyAnalysis
            {
                Found = true,
                Issues = [new ComplianceIssue { Code = "PP_MISSING_RETENTION", Severity = "high", Message = "Missing retention" }]
            },
            CookiePolicy = new PolicyAnalysis { Found = false, Issues = [] },
            ConsentBanner = new ConsentBannerAnalysis { Issues = [] },
            Recommendations = ["Add cookie policy"]
        };

        var result = LegislativeScanner.MapToLegislativeResult(response, "https://example.com/privacy", null);

        result.ComplianceScore.Should().Be(75);
        result.PrivacyPolicy!.Found.Should().BeTrue();
        result.PrivacyPolicy.Url.Should().Be("https://example.com/privacy");
        result.PrivacyPolicy.Issues.Should().HaveCount(1);
        result.CookiePolicy!.Found.Should().BeFalse();
        result.Recommendations.Should().Contain("Add cookie policy");
    }
}
