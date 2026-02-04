# TDDAB Plan: 04-legislative-scan

## Overview
Pridať legislative/GDPR compliance analýzu pomocou Gemini AI.

## Baseline
- Master branch: 94 tests, version 1.2.0
- Feature 05-site-discovery (pending merge): 101 tests, version 1.4.0

## TDDAB Blocks

---

### TDDAB-1: Legislative Models

#### 1.1 Tests First (RED)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli.Tests\Models\LegislativeResultTests.cs`

```csharp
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
```

#### 1.2 Implementation (GREEN)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScanner\Models\LegislativeResult.cs`

```csharp
using System.Text.Json.Serialization;

namespace CookieScanner.Models;

public class LegislativeResult
{
    [JsonPropertyName("complianceScore")]
    public int ComplianceScore { get; set; }

    [JsonPropertyName("privacyPolicy")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PolicyInfo? PrivacyPolicy { get; set; }

    [JsonPropertyName("cookiePolicy")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PolicyInfo? CookiePolicy { get; set; }

    [JsonPropertyName("consentBannerIssues")]
    public List<ComplianceIssue> ConsentBannerIssues { get; set; } = [];

    [JsonPropertyName("recommendations")]
    public List<string> Recommendations { get; set; } = [];
}

public class PolicyInfo
{
    [JsonPropertyName("found")]
    public bool Found { get; set; }

    [JsonPropertyName("url")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Url { get; set; }

    [JsonPropertyName("issues")]
    public List<ComplianceIssue> Issues { get; set; } = [];
}

public class ComplianceIssue
{
    [JsonPropertyName("code")]
    public required string Code { get; set; }

    [JsonPropertyName("severity")]
    public required string Severity { get; set; }

    [JsonPropertyName("message")]
    public required string Message { get; set; }
}
```

#### 1.3 Verification

```
Use build-agent to build CookieScannerCli.sln
→ Expected: ✅ CLEAN

Use test-agent to run tests for LegislativeResultTests
→ Expected: ✅ ALL PASS (6 tests)
```

---

### TDDAB-2: Gemini Contracts

#### 2.1 Tests First (RED)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli.Tests\Models\GeminiContractsTests.cs`

```csharp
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
```

#### 2.2 Implementation (GREEN)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScanner\Models\GeminiContracts.cs`

```csharp
using System.Text.Json.Serialization;

namespace CookieScanner.Models;

// === Find Policies Request/Response ===

public class FindPoliciesRequest
{
    [JsonPropertyName("task")]
    public string Task => "find_policy_pages";

    [JsonPropertyName("urls")]
    public required List<string> Urls { get; set; }
}

public class FindPoliciesResponse
{
    [JsonPropertyName("privacy_policy_url")]
    public string? PrivacyPolicyUrl { get; set; }

    [JsonPropertyName("cookie_policy_url")]
    public string? CookiePolicyUrl { get; set; }

    [JsonPropertyName("terms_url")]
    public string? TermsUrl { get; set; }

    [JsonPropertyName("confidence")]
    public double Confidence { get; set; }
}

// === Analyze Compliance Request/Response ===

public class AnalyzeComplianceRequest
{
    [JsonPropertyName("task")]
    public string Task => "analyze_compliance";

    [JsonPropertyName("website")]
    public required string Website { get; set; }

    [JsonPropertyName("privacy_policy")]
    public PolicyContent? PrivacyPolicy { get; set; }

    [JsonPropertyName("cookie_policy")]
    public PolicyContent? CookiePolicy { get; set; }

    [JsonPropertyName("detected_cookies")]
    public required List<DetectedCookie> DetectedCookies { get; set; }

    [JsonPropertyName("consent_banner")]
    public required ConsentBannerData ConsentBanner { get; set; }
}

public class PolicyContent
{
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("content")]
    public string? Content { get; set; }
}

public class DetectedCookie
{
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    [JsonPropertyName("category")]
    public required string Category { get; set; }

    [JsonPropertyName("duration")]
    public string? Duration { get; set; }
}

public class ConsentBannerData
{
    [JsonPropertyName("detected")]
    public bool Detected { get; set; }

    [JsonPropertyName("has_reject_button")]
    public bool HasRejectButton { get; set; }

    [JsonPropertyName("blocks_before_consent")]
    public bool BlocksBeforeConsent { get; set; }
}

public class AnalyzeComplianceResponse
{
    [JsonPropertyName("compliance_score")]
    public int ComplianceScore { get; set; }

    [JsonPropertyName("privacy_policy")]
    public PolicyAnalysis? PrivacyPolicy { get; set; }

    [JsonPropertyName("cookie_policy")]
    public PolicyAnalysis? CookiePolicy { get; set; }

    [JsonPropertyName("consent_banner")]
    public ConsentBannerAnalysis? ConsentBanner { get; set; }

    [JsonPropertyName("recommendations")]
    public List<string> Recommendations { get; set; } = [];
}

public class PolicyAnalysis
{
    [JsonPropertyName("found")]
    public bool Found { get; set; }

    [JsonPropertyName("issues")]
    public List<ComplianceIssue> Issues { get; set; } = [];
}

public class ConsentBannerAnalysis
{
    [JsonPropertyName("issues")]
    public List<ComplianceIssue> Issues { get; set; } = [];
}
```

#### 2.3 Verification

```
Use build-agent to build CookieScannerCli.sln
→ Expected: ✅ CLEAN

Use test-agent to run tests for GeminiContractsTests
→ Expected: ✅ ALL PASS (6 tests)
```

---

### TDDAB-3: GeminiService

#### 3.1 Tests First (RED)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli.Tests\Services\GeminiServiceTests.cs`

```csharp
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
```

#### 3.2 Implementation (GREEN)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScanner\Services\GeminiService.cs`

```csharp
using System.Text;
using System.Text.Json;
using CookieScanner.Models;

namespace CookieScanner.Services;

public class GeminiService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false
    };

    private const string FindPoliciesSystemPrompt = """
        You are a URL classifier. Given a list of URLs, identify which ones are likely privacy policy, cookie policy, or terms of service pages based on URL patterns and common naming conventions.

        RULES:
        - Only return URLs from the provided list
        - Return null if no matching page found
        - confidence is 0.0-1.0 based on URL clarity (e.g., /privacy = 1.0, /legal = 0.7)

        RESPOND ONLY WITH VALID JSON matching this exact schema:
        {"privacy_policy_url": "url or null", "cookie_policy_url": "url or null", "terms_url": "url or null", "confidence": 0.0-1.0}

        No explanations. No markdown. Just JSON.
        """;

    private const string AnalyzeComplianceSystemPrompt = """
        You are a GDPR compliance auditor. Analyze the provided website data and return a compliance assessment.

        SCORING (0-100):
        - Start at 100
        - Critical issue: -25 points
        - High issue: -15 points
        - Medium issue: -10 points
        - Low issue: -5 points
        - Minimum score is 0

        ISSUE CODES:
        Privacy Policy: PP_NOT_FOUND, PP_MISSING_CONTACT, PP_MISSING_RIGHTS, PP_MISSING_RETENTION, PP_MISSING_THIRD_PARTIES, PP_MISSING_PURPOSE, PP_MISSING_DATA_CATEGORIES
        Cookie Policy: CP_NOT_FOUND, CP_MISSING_DURATION, CP_MISSING_TYPES, CP_UNDECLARED_COOKIES
        Consent Banner: CB_NOT_FOUND, CB_NO_REJECT, CB_NO_PRIOR_CONSENT, CB_UNEQUAL_BUTTONS

        SEVERITY LEVELS: critical, high, medium, low

        RESPOND ONLY WITH VALID JSON matching this exact schema:
        {
          "compliance_score": 0-100,
          "privacy_policy": {"found": bool, "issues": [{"code": "string", "severity": "string", "message": "string"}]},
          "cookie_policy": {"found": bool, "issues": [{"code": "string", "severity": "string", "message": "string"}]},
          "consent_banner": {"issues": [{"code": "string", "severity": "string", "message": "string"}]},
          "recommendations": ["string"]
        }

        No explanations. No markdown. Just JSON.
        """;

    public GeminiService(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new ArgumentException("API key is required", nameof(apiKey));

        _apiKey = apiKey;
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    }

    public async Task<FindPoliciesResponse> FindPolicyPagesAsync(List<string> urls)
    {
        var prompt = BuildFindPoliciesPrompt(urls);
        var responseText = await CallGeminiAsync(FindPoliciesSystemPrompt, prompt);
        return ParseFindPoliciesResponse(responseText);
    }

    public async Task<AnalyzeComplianceResponse> AnalyzeComplianceAsync(AnalyzeComplianceRequest request)
    {
        var prompt = BuildAnalyzeCompliancePrompt(request);
        var responseText = await CallGeminiAsync(AnalyzeComplianceSystemPrompt, prompt);
        return ParseAnalyzeComplianceResponse(responseText);
    }

    public static string BuildFindPoliciesPrompt(List<string> urls)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Find privacy policy, cookie policy, and terms pages from these URLs:");
        sb.AppendLine();
        foreach (var url in urls)
        {
            sb.AppendLine($"- {url}");
        }
        sb.AppendLine();
        sb.AppendLine("Return JSON with: privacy_policy_url, cookie_policy_url, terms_url, confidence");
        return sb.ToString();
    }

    public static string BuildAnalyzeCompliancePrompt(AnalyzeComplianceRequest request)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Analyze GDPR compliance for: {request.Website}");
        sb.AppendLine();

        if (request.PrivacyPolicy != null)
        {
            sb.AppendLine($"PRIVACY POLICY ({request.PrivacyPolicy.Url}):");
            sb.AppendLine(request.PrivacyPolicy.Content ?? "(no content)");
            sb.AppendLine();
        }
        else
        {
            sb.AppendLine("PRIVACY POLICY: NOT FOUND");
            sb.AppendLine();
        }

        if (request.CookiePolicy != null)
        {
            sb.AppendLine($"COOKIE POLICY ({request.CookiePolicy.Url}):");
            sb.AppendLine(request.CookiePolicy.Content ?? "(no content)");
            sb.AppendLine();
        }
        else
        {
            sb.AppendLine("COOKIE POLICY: NOT FOUND");
            sb.AppendLine();
        }

        sb.AppendLine("DETECTED COOKIES:");
        foreach (var cookie in request.DetectedCookies)
        {
            sb.AppendLine($"- {cookie.Name} ({cookie.Category}) - {cookie.Duration ?? "session"}");
        }
        sb.AppendLine();

        sb.AppendLine("CONSENT BANNER:");
        sb.AppendLine($"- Detected: {request.ConsentBanner.Detected}");
        sb.AppendLine($"- Has Reject Button: {request.ConsentBanner.HasRejectButton}");
        sb.AppendLine($"- Blocks Before Consent: {request.ConsentBanner.BlocksBeforeConsent}");
        sb.AppendLine();

        sb.AppendLine("Return JSON with: compliance_score, privacy_policy, cookie_policy, consent_banner, recommendations");
        return sb.ToString();
    }

    public static FindPoliciesResponse ParseFindPoliciesResponse(string json)
    {
        return JsonSerializer.Deserialize<FindPoliciesResponse>(json, JsonOptions)
            ?? throw new JsonException("Failed to parse FindPoliciesResponse");
    }

    public static AnalyzeComplianceResponse ParseAnalyzeComplianceResponse(string json)
    {
        return JsonSerializer.Deserialize<AnalyzeComplianceResponse>(json, JsonOptions)
            ?? throw new JsonException("Failed to parse AnalyzeComplianceResponse");
    }

    private async Task<string> CallGeminiAsync(string systemPrompt, string userPrompt)
    {
        var requestBody = new
        {
            system_instruction = new { parts = new[] { new { text = systemPrompt } } },
            contents = new[] { new { parts = new[] { new { text = userPrompt } } } },
            generationConfig = new { response_mime_type = "application/json" }
        };

        var content = new StringContent(
            JsonSerializer.Serialize(requestBody),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PostAsync($"{BaseUrl}?key={_apiKey}", content);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(responseJson);

        var text = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        return text ?? throw new InvalidOperationException("Empty response from Gemini");
    }
}
```

#### 3.3 Verification

```
Use build-agent to build CookieScannerCli.sln
→ Expected: ✅ CLEAN

Use test-agent to run tests for GeminiServiceTests
→ Expected: ✅ ALL PASS (8 tests)
```

---

### TDDAB-4: LegislativeScanner

#### 4.1 Tests First (RED)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli.Tests\Services\LegislativeScannerTests.cs`

```csharp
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
            HasRejectOption = true,
            BlocksBeforeConsent = true
        };

        var result = LegislativeScanner.MapConsentBannerToData(banner);

        result.Detected.Should().BeTrue();
        result.HasRejectButton.Should().BeTrue();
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
```

#### 4.2 Implementation (GREEN)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScanner\Services\LegislativeScanner.cs`

```csharp
using CookieScanner.Models;

namespace CookieScanner.Services;

public class LegislativeScanner
{
    private readonly GeminiService _gemini;
    private readonly HttpClient _httpClient;

    public LegislativeScanner(string geminiApiKey)
    {
        if (string.IsNullOrWhiteSpace(geminiApiKey))
            throw new ArgumentException("Gemini API key is required", nameof(geminiApiKey));

        _gemini = new GeminiService(geminiApiKey);
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
    }

    public async Task<LegislativeResult> ScanAsync(
        string websiteUrl,
        List<string> discoveredUrls,
        List<CookieInfo> detectedCookies,
        ConsentBannerInfo? consentBanner,
        IProgress<(int percent, string message)>? progress = null)
    {
        try
        {
            // Step 1: Find policy pages
            progress?.Report((0, "Finding policy pages..."));
            var policies = await _gemini.FindPolicyPagesAsync(discoveredUrls);

            // Step 2: Fetch policy content
            progress?.Report((30, "Fetching policy content..."));
            var privacyContent = policies.PrivacyPolicyUrl != null
                ? await FetchPageContentAsync(policies.PrivacyPolicyUrl)
                : null;

            var cookieContent = policies.CookiePolicyUrl != null
                ? await FetchPageContentAsync(policies.CookiePolicyUrl)
                : null;

            // Step 3: Build analysis request
            progress?.Report((60, "Analyzing compliance..."));
            var request = new AnalyzeComplianceRequest
            {
                Website = websiteUrl,
                PrivacyPolicy = privacyContent != null
                    ? new PolicyContent { Url = policies.PrivacyPolicyUrl, Content = privacyContent }
                    : null,
                CookiePolicy = cookieContent != null
                    ? new PolicyContent { Url = policies.CookiePolicyUrl, Content = cookieContent }
                    : null,
                DetectedCookies = MapCookiesToDetectedCookies(detectedCookies),
                ConsentBanner = MapConsentBannerToData(consentBanner)
            };

            // Step 4: Analyze with Gemini
            var response = await _gemini.AnalyzeComplianceAsync(request);

            progress?.Report((100, "Compliance analysis complete"));
            return MapToLegislativeResult(response, policies.PrivacyPolicyUrl, policies.CookiePolicyUrl);
        }
        catch (Exception ex)
        {
            // Return a result with error info rather than throwing
            return new LegislativeResult
            {
                ComplianceScore = 0,
                Recommendations = [$"Analysis failed: {ex.Message}"]
            };
        }
    }

    private async Task<string?> FetchPageContentAsync(string url)
    {
        try
        {
            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return null;

            var html = await response.Content.ReadAsStringAsync();

            // Extract text content from HTML (simple approach)
            // Remove scripts and styles, then strip tags
            html = System.Text.RegularExpressions.Regex.Replace(html, @"<script[^>]*>[\s\S]*?</script>", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            html = System.Text.RegularExpressions.Regex.Replace(html, @"<style[^>]*>[\s\S]*?</style>", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            html = System.Text.RegularExpressions.Regex.Replace(html, @"<[^>]+>", " ");
            html = System.Text.RegularExpressions.Regex.Replace(html, @"\s+", " ");

            // Limit content length for API
            return html.Length > 10000 ? html[..10000] : html;
        }
        catch
        {
            return null;
        }
    }

    public static List<DetectedCookie> MapCookiesToDetectedCookies(List<CookieInfo> cookies)
    {
        return cookies.Select(c => new DetectedCookie
        {
            Name = c.Name,
            Category = c.Category,
            Duration = c.Expires.HasValue
                ? GetDurationString(c.Expires.Value - DateTime.UtcNow)
                : "session"
        }).ToList();
    }

    private static string GetDurationString(TimeSpan duration)
    {
        if (duration.TotalDays > 365)
            return $"{(int)(duration.TotalDays / 365)} years";
        if (duration.TotalDays > 30)
            return $"{(int)(duration.TotalDays / 30)} months";
        if (duration.TotalDays > 1)
            return $"{(int)duration.TotalDays} days";
        return "less than a day";
    }

    public static ConsentBannerData MapConsentBannerToData(ConsentBannerInfo? banner)
    {
        if (banner == null)
        {
            return new ConsentBannerData
            {
                Detected = false,
                HasRejectButton = false,
                BlocksBeforeConsent = false
            };
        }

        return new ConsentBannerData
        {
            Detected = banner.Detected,
            HasRejectButton = banner.HasRejectOption,
            BlocksBeforeConsent = banner.BlocksBeforeConsent
        };
    }

    public static LegislativeResult MapToLegislativeResult(
        AnalyzeComplianceResponse response,
        string? privacyPolicyUrl,
        string? cookiePolicyUrl)
    {
        return new LegislativeResult
        {
            ComplianceScore = response.ComplianceScore,
            PrivacyPolicy = response.PrivacyPolicy != null
                ? new PolicyInfo
                {
                    Found = response.PrivacyPolicy.Found,
                    Url = privacyPolicyUrl,
                    Issues = response.PrivacyPolicy.Issues
                }
                : null,
            CookiePolicy = response.CookiePolicy != null
                ? new PolicyInfo
                {
                    Found = response.CookiePolicy.Found,
                    Url = cookiePolicyUrl,
                    Issues = response.CookiePolicy.Issues
                }
                : null,
            ConsentBannerIssues = response.ConsentBanner?.Issues ?? [],
            Recommendations = response.Recommendations
        };
    }
}
```

#### 4.3 Verification

```
Use build-agent to build CookieScannerCli.sln
→ Expected: ✅ CLEAN

Use test-agent to run tests for LegislativeScannerTests
→ Expected: ✅ ALL PASS (6 tests)
```

---

### TDDAB-5: Integration

**Note:** This block is configuration/integration only - no new tests needed.

#### 5.1 Modify ScanResult.cs

**File:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScanner\Models\ScanResult.cs`

**Add after Performance property:**
```csharp
[JsonPropertyName("legislative")]
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public LegislativeResult? Legislative { get; set; }
```

#### 5.2 Modify ScanRequest.cs

**File:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScanner\Models\ScanRequest.cs`

**Add property:**
```csharp
[JsonPropertyName("geminiApiKey")]
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public string? GeminiApiKey { get; set; }
```

#### 5.3 Modify CookieScannerService.cs

**File:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScanner\Services\CookieScannerService.cs`

**Add field:**
```csharp
private readonly LegislativeScanner? _legislativeScanner;
```

**Add at end of ScanAsync, before `await context.CloseAsync();`:**
```csharp
// Legislative Compliance Scan (requires Gemini API key)
if (!string.IsNullOrEmpty(request.GeminiApiKey))
{
    progress?.Report((90, "Running legislative compliance scan..."));
    var legislativeScanner = new LegislativeScanner(request.GeminiApiKey);

    // Get URLs from SEO crawl results (if available)
    var discoveredUrls = result.Seo?.Pages?.Select(p => p.Url).ToList() ?? [request.Url];

    result.Legislative = await legislativeScanner.ScanAsync(
        request.Url,
        discoveredUrls,
        result.CookiesAfterAccept.Count > 0 ? result.CookiesAfterAccept : result.CookiesBeforeConsent,
        result.ConsentBanner,
        progress);
}
```

#### 5.4 Verification

```
Use build-agent to build CookieScannerCli.sln
→ Expected: ✅ CLEAN
```

---

### TDDAB-6: Manifest Update

**Note:** This block is configuration only - no tests needed.

#### 6.1 Update manifest.json

**File:** `C:\programming\fancysoft\scripts\ProcessExecutor\manifest.json`

**Changes:**
1. Version: `"1.2.0"` → `"1.5.0"`
2. Description: Add "with legislative compliance scan"
3. Add to input.properties:
```json
"geminiApiKey": {
  "type": "string",
  "description": "Gemini API key for AI-powered legislative compliance analysis (optional)"
}
```
4. Add to output.properties:
```json
"legislative": {
  "type": "object",
  "description": "Legislative/GDPR compliance analysis results",
  "properties": {
    "complianceScore": { "type": "integer", "minimum": 0, "maximum": 100 },
    "privacyPolicy": { "type": "object" },
    "cookiePolicy": { "type": "object" },
    "consentBannerIssues": { "type": "array" },
    "recommendations": { "type": "array" }
  }
}
```

#### 6.2 Verification

```
Use build-agent to build CookieScannerCli.sln
→ Expected: ✅ CLEAN
```

---

## Summary

| Block | Scope | New Tests | Total After | Status |
|-------|-------|-----------|-------------|---------|
| TDDAB-1 | Legislative Models | 6 | 100 | ✅ DONE |
| TDDAB-2 | Gemini Contracts | 6 | 106 | ✅ DONE |
| TDDAB-3 | GeminiService | 8 | 114 | ✅ DONE |
| TDDAB-4 | LegislativeScanner | 6 | 120 | ✅ DONE |
| TDDAB-5 | Integration | 0 | 120 | ✅ DONE |
| TDDAB-6 | Manifest | 0 | 120 | ✅ DONE |

**FINAL RESULT: 125 tests passing** (5 extra from theory test variations)

## Notes
- Gemini API key je optional - ak nie je poskytnutý, legislative scan sa preskočí
- Baseline: Master má 94 testov, feature skončí s ~120 testami
- Všetky Gemini prompty majú presné JSON schémy pre konzistentné výstupy
- System prompty obsahujú presné issue codes a severity levels
