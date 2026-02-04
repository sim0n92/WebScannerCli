using System.Text.Json;
using CookieScanner.Models;
using CookieScanner.Services;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Services;

public class GeminiServiceTests
{
    [Fact]
    public void Constructor_WithEmptyApiKey_ShouldThrow()
    {
        var act = () => new GeminiService("");

        act.Should().Throw<ArgumentException>()
            .WithMessage("*API key*");
    }

    [Fact]
    public void Constructor_WithNullApiKey_ShouldThrow()
    {
        var act = () => new GeminiService(null!);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_WithValidApiKey_ShouldSucceed()
    {
        var service = new GeminiService("test-api-key");

        service.Should().NotBeNull();
    }

    [Fact]
    public void BuildFindPoliciesPrompt_ShouldContainUrls()
    {
        var urls = new List<string> { "https://example.com/", "https://example.com/about" };

        var prompt = GeminiService.BuildFindPoliciesPrompt(urls);

        prompt.Should().Contain("https://example.com/");
        prompt.Should().Contain("https://example.com/about");
        prompt.Should().Contain("privacy_policy_url");
    }

    [Fact]
    public void BuildAnalyzeCompliancePrompt_ShouldContainAllData()
    {
        var request = new AnalyzeComplianceRequest
        {
            Website = "https://example.com",
            PrivacyPolicy = new PolicyContent { Url = "https://example.com/privacy", Content = "We collect data..." },
            DetectedCookies = [new DetectedCookie { Name = "_ga", Category = "analytics" }],
            ConsentBanner = new ConsentBannerData { Detected = true, BlocksBeforeConsent = false }
        };

        var prompt = GeminiService.BuildAnalyzeCompliancePrompt(request);

        prompt.Should().Contain("https://example.com");
        prompt.Should().Contain("We collect data...");
        prompt.Should().Contain("_ga");
        prompt.Should().Contain("compliance_score");
    }

    [Fact]
    public void ParseFindPoliciesResponse_ValidJson_ReturnsObject()
    {
        var json = """{"privacy_policy_url":"https://example.com/privacy","cookie_policy_url":null,"terms_url":null,"confidence":0.9}""";

        var result = GeminiService.ParseFindPoliciesResponse(json);

        result.Should().NotBeNull();
        result.PrivacyPolicyUrl.Should().Be("https://example.com/privacy");
        result.Confidence.Should().BeApproximately(0.9, 0.01);
    }

    [Fact]
    public void ParseFindPoliciesResponse_InvalidJson_ShouldThrow()
    {
        var json = "not valid json";

        var act = () => GeminiService.ParseFindPoliciesResponse(json);

        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void ParseAnalyzeComplianceResponse_ValidJson_ReturnsObject()
    {
        var json = """{"compliance_score":85,"privacy_policy":{"found":true,"issues":[]},"cookie_policy":{"found":false,"issues":[]},"consent_banner":{"issues":[]},"recommendations":[]}""";

        var result = GeminiService.ParseAnalyzeComplianceResponse(json);

        result.Should().NotBeNull();
        result.ComplianceScore.Should().Be(85);
        result.PrivacyPolicy!.Found.Should().BeTrue();
    }
}
