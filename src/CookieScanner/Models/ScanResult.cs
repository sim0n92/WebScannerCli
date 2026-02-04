using System.Text.Json.Serialization;

namespace CookieScanner.Models;

public class ScanResult
{
    [JsonPropertyName("url")]
    public required string Url { get; set; }

    [JsonPropertyName("scanDate")]
    public DateTime ScanDate { get; set; }

    [JsonPropertyName("hasConsentBanner")]
    public bool HasConsentBanner { get; set; }

    [JsonPropertyName("consentBanner")]
    public ConsentBannerInfo? ConsentBanner { get; set; }

    [JsonPropertyName("cookiesBeforeConsent")]
    public List<CookieInfo> CookiesBeforeConsent { get; set; } = [];

    [JsonPropertyName("cookiesAfterAccept")]
    public List<CookieInfo> CookiesAfterAccept { get; set; } = [];

    [JsonPropertyName("cookiesAfterReject")]
    public List<CookieInfo> CookiesAfterReject { get; set; } = [];

    [JsonPropertyName("scriptsBeforeConsent")]
    public List<ScriptInfo> ScriptsBeforeConsent { get; set; } = [];

    [JsonPropertyName("scriptsAfterAccept")]
    public List<ScriptInfo> ScriptsAfterAccept { get; set; } = [];

    [JsonPropertyName("googleConsentMode")]
    public GoogleConsentModeInfo? GoogleConsentMode { get; set; }

    [JsonPropertyName("summary")]
    public ScanSummary Summary { get; set; } = new();

    [JsonPropertyName("seo")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SeoResult? Seo { get; set; }

    [JsonPropertyName("performance")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PerformanceResult? Performance { get; set; }

    [JsonPropertyName("legislative")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public LegislativeResult? Legislative { get; set; }

    [JsonPropertyName("error")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Error { get; set; }

    [JsonPropertyName("discoveredUrls")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? DiscoveredUrls { get; set; }
}

public class ScanSummary
{
    [JsonPropertyName("totalCookies")]
    public int TotalCookies { get; set; }

    [JsonPropertyName("necessary")]
    public int Necessary { get; set; }

    [JsonPropertyName("preferences")]
    public int Preferences { get; set; }

    [JsonPropertyName("analytics")]
    public int Analytics { get; set; }

    [JsonPropertyName("marketing")]
    public int Marketing { get; set; }

    [JsonPropertyName("unknown")]
    public int Unknown { get; set; }

    [JsonPropertyName("blocksCorrectly")]
    public bool BlocksCorrectly { get; set; }
}

public class ScriptInfo
{
    [JsonPropertyName("url")]
    public required string Url { get; set; }

    [JsonPropertyName("name")]
    public required string Name { get; set; }

    [JsonPropertyName("category")]
    public required string Category { get; set; }
}

public class GoogleConsentModeInfo
{
    [JsonPropertyName("detected")]
    public bool Detected { get; set; }

    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("defaultSettings")]
    public Dictionary<string, string>? DefaultSettings { get; set; }
}
