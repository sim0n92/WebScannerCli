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
