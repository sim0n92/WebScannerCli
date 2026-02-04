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
