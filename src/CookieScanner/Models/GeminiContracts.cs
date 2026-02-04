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
