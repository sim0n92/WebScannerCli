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

            // Rate limit protection - Gemini free tier has ~15 req/min
            await Task.Delay(2000);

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
            HasRejectButton = banner.Type == "explicit", // explicit means both accept/reject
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
