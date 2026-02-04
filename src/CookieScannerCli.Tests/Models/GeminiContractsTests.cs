using System.Text.Json;
using CookieScanner.Models;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Models;

public class GeminiContractsTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false
    };

    [Fact]
    public void FindPoliciesRequest_SerializesToCorrectJson()
    {
        var request = new FindPoliciesRequest
        {
            Urls = ["https://example.com/", "https://example.com/about"]
        };

        var json = JsonSerializer.Serialize(request, JsonOptions);

        json.Should().Contain("\"task\":\"find_policy_pages\"");
        json.Should().Contain("\"urls\":[");
    }

    [Fact]
    public void FindPoliciesResponse_DeserializesFromJson()
    {
        var json = """
        {
            "privacy_policy_url": "https://example.com/privacy",
            "cookie_policy_url": null,
            "terms_url": "https://example.com/terms",
            "confidence": 0.95
        }
        """;

        var response = JsonSerializer.Deserialize<FindPoliciesResponse>(json, JsonOptions);

        response.Should().NotBeNull();
        response!.PrivacyPolicyUrl.Should().Be("https://example.com/privacy");
        response.CookiePolicyUrl.Should().BeNull();
        response.TermsUrl.Should().Be("https://example.com/terms");
        response.Confidence.Should().BeApproximately(0.95, 0.01);
    }

    [Fact]
    public void AnalyzeComplianceRequest_SerializesToCorrectJson()
    {
        var request = new AnalyzeComplianceRequest
        {
            Website = "https://example.com",
            DetectedCookies =
            [
                new DetectedCookie { Name = "_ga", Category = "analytics", Duration = "2 years" }
            ],
            ConsentBanner = new ConsentBannerData
            {
                Detected = true,
                HasRejectButton = true,
                BlocksBeforeConsent = false
            }
        };

        var json = JsonSerializer.Serialize(request, JsonOptions);

        json.Should().Contain("\"task\":\"analyze_compliance\"");
        json.Should().Contain("\"website\":\"https://example.com\"");
        json.Should().Contain("\"detected_cookies\":");
    }

    [Fact]
    public void AnalyzeComplianceResponse_DeserializesFromJson()
    {
        var json = """
        {
            "compliance_score": 75,
            "privacy_policy": {
                "found": true,
                "issues": [
                    { "code": "PP_MISSING_RETENTION", "severity": "high", "message": "Missing retention" }
                ]
            },
            "cookie_policy": {
                "found": false,
                "issues": []
            },
            "consent_banner": {
                "issues": []
            },
            "recommendations": ["Add cookie policy"]
        }
        """;

        var response = JsonSerializer.Deserialize<AnalyzeComplianceResponse>(json, JsonOptions);

        response.Should().NotBeNull();
        response!.ComplianceScore.Should().Be(75);
        response.PrivacyPolicy!.Found.Should().BeTrue();
        response.PrivacyPolicy.Issues.Should().HaveCount(1);
        response.CookiePolicy!.Found.Should().BeFalse();
        response.Recommendations.Should().Contain("Add cookie policy");
    }

    [Fact]
    public void DetectedCookie_MapsCorrectFields()
    {
        var cookie = new DetectedCookie
        {
            Name = "_ga",
            Category = "analytics",
            Duration = "2 years"
        };

        cookie.Name.Should().Be("_ga");
        cookie.Category.Should().Be("analytics");
        cookie.Duration.Should().Be("2 years");
    }

    [Fact]
    public void ConsentBannerData_MapsCorrectFields()
    {
        var banner = new ConsentBannerData
        {
            Detected = true,
            HasRejectButton = true,
            BlocksBeforeConsent = false
        };

        banner.Detected.Should().BeTrue();
        banner.HasRejectButton.Should().BeTrue();
        banner.BlocksBeforeConsent.Should().BeFalse();
    }
}
