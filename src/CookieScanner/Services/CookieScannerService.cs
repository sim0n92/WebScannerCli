using CookieScanner.Models;
using Microsoft.Playwright;

namespace CookieScanner.Services;

public class CookieScannerService : IAsyncDisposable
{
    private readonly CookieCategorizer _categorizer = new();
    private readonly ConsentDetector _consentDetector = new();
    private readonly SeoCrawlerService _seoCrawler = new();
    private readonly DiscoveryService _discoveryService = new();
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public async Task<ScanResult> ScanAsync(ScanRequest request, IProgress<(int percent, string message)>? progress = null)
    {
        var result = new ScanResult
        {
            Url = request.Url,
            ScanDate = DateTime.UtcNow
        };

        try
        {
            progress?.Report((5, "Validating input..."));

            if (!Uri.TryCreate(request.Url, UriKind.Absolute, out var uri))
            {
                result.Error = "Invalid URL format";
                return result;
            }

            // BREAKING CHANGE: discoveryLimit is required
            if (!request.IsDiscoveryEnabled)
            {
                result.Error = "discoveryLimit must be greater than 0. Discovery is required.";
                return result;
            }

            progress?.Report((10, "Starting browser..."));
            await InitializeBrowserAsync();

            var context = await _browser!.NewContextAsync(new BrowserNewContextOptions
            {
                UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36"
            });

            var page = await context.NewPageAsync();

            // Phase 1: DISCOVERY (runs first!)
            progress?.Report((15, "Starting discovery..."));
            result.DiscoveredUrls = await _discoveryService.DiscoverAsync(
                page,
                request.Url,
                request.DiscoveryLimit,
                progress);

            if (request.Modules.Cookies)
            {
                // Set up script tracking
                var scriptTracker = new ScriptTracker();
                page.Request += (_, req) => scriptTracker.TrackRequest(req);

                // Phase 1: Get cookies and scripts before any interaction
                progress?.Report((30, $"Loading {request.Url}..."));
                await page.GotoAsync(request.Url, new PageGotoOptions
                {
                    WaitUntil = WaitUntilState.DOMContentLoaded,
                    Timeout = 15000
                });

                await page.WaitForTimeoutAsync(1500);

                result.CookiesBeforeConsent = await GetCookiesAsync(context, uri.Host);
                result.ScriptsBeforeConsent = scriptTracker.GetTrackedScripts();

                // Detect Google Consent Mode
                progress?.Report((40, "Detecting Google Consent Mode..."));
                result.GoogleConsentMode = await ScriptTracker.DetectGoogleConsentModeAsync(page);

                // Phase 2: Detect consent banner
                progress?.Report((50, "Detecting consent banner..."));
                var bannerInfo = await _consentDetector.DetectAsync(page);
                result.HasConsentBanner = bannerInfo.Detected;
                result.ConsentBanner = bannerInfo;

                if (bannerInfo.Detected)
                {
                    // Phase 3: Accept all cookies
                    progress?.Report((70, "Clicking accept..."));
                    scriptTracker.Clear();
                    var accepted = await _consentDetector.TryAcceptAsync(page);
                    if (accepted)
                    {
                        await page.WaitForTimeoutAsync(1500);
                        result.CookiesAfterAccept = await GetCookiesAsync(context, uri.Host);
                        result.ScriptsAfterAccept = scriptTracker.GetTrackedScripts();
                    }

                    // Phase 4: Reject and get cookies after rejection
                    progress?.Report((85, "Reloading for reject test..."));
                    await context.ClearCookiesAsync();
                    await page.GotoAsync(request.Url, new PageGotoOptions
                    {
                        WaitUntil = WaitUntilState.DOMContentLoaded,
                        Timeout = 15000
                    });
                    await page.WaitForTimeoutAsync(1500);

                    var rejected = await _consentDetector.TryRejectAsync(page);
                    if (rejected)
                    {
                        await page.WaitForTimeoutAsync(1500);
                        result.CookiesAfterReject = await GetCookiesAsync(context, uri.Host);
                    }

                    bannerInfo.BlocksBeforeConsent = DetermineBlocksCorrectly(
                        result.CookiesBeforeConsent,
                        result.CookiesAfterAccept,
                        result.ScriptsBeforeConsent,
                        result.ScriptsAfterAccept);
                }
                else
                {
                    result.CookiesAfterAccept = result.CookiesBeforeConsent;
                    result.CookiesAfterReject = result.CookiesBeforeConsent;
                    result.ScriptsAfterAccept = result.ScriptsBeforeConsent;
                }

                progress?.Report((75, "Calculating cookie summary..."));
                result.Summary = CalculateSummary(result);
            }

            // Phase 3: SEO & Performance Analysis (uses discovered URLs)
            if (request.Modules.Seo || request.Modules.Performance)
            {
                progress?.Report((80, "Starting SEO & Performance analysis..."));
                var maxPages = Math.Min(request.GetEffectiveMaxPages(), result.DiscoveredUrls?.Count ?? 1);
                var urlsToAnalyze = result.DiscoveredUrls?.Take(maxPages).ToList() ?? [request.Url];

                var (seo, performance) = await _seoCrawler.CrawlUrlsAsync(page, request.Url, urlsToAnalyze, progress);

                if (request.Modules.Seo)
                    result.Seo = seo;

                if (request.Modules.Performance)
                    result.Performance = performance;
            }

            // Phase 4: Legislative Compliance Scan
            if (request.Modules.Legislative && !string.IsNullOrEmpty(request.GeminiApiKey))
            {
                progress?.Report((90, "Running legislative compliance scan..."));
                var legislativeScanner = new LegislativeScanner(request.GeminiApiKey);

                var discoveredUrls = result.DiscoveredUrls ?? [request.Url];

                result.Legislative = await legislativeScanner.ScanAsync(
                    request.Url,
                    discoveredUrls,
                    result.CookiesAfterAccept.Count > 0 ? result.CookiesAfterAccept : result.CookiesBeforeConsent,
                    result.ConsentBanner,
                    progress);
            }

            await context.CloseAsync();
        }
        catch (Exception ex)
        {
            result.Error = ex.Message;
        }

        return result;
    }

    private async Task InitializeBrowserAsync()
    {
        if (_playwright == null)
        {
            _playwright = await Playwright.CreateAsync();
        }

        if (_browser == null)
        {
            _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = true
            });
        }
    }

    private async Task<List<CookieInfo>> GetCookiesAsync(IBrowserContext context, string mainHost)
    {
        var playwrightCookies = await context.CookiesAsync();
        var result = new List<CookieInfo>();

        foreach (var cookie in playwrightCookies)
        {
            var category = _categorizer.Categorize(cookie.Name, cookie.Domain);
            var isFirstParty = IsFirstPartyCookie(cookie.Domain, mainHost);

            result.Add(new CookieInfo
            {
                Name = cookie.Name,
                Value = cookie.Value,
                Domain = cookie.Domain,
                Path = cookie.Path,
                Expires = cookie.Expires > 0
                    ? DateTimeOffset.FromUnixTimeSeconds((long)cookie.Expires).UtcDateTime
                    : null,
                HttpOnly = cookie.HttpOnly,
                Secure = cookie.Secure,
                SameSite = cookie.SameSite.ToString(),
                Category = _categorizer.GetCategoryString(category),
                IsFirstParty = isFirstParty
            });
        }

        return result;
    }

    private static bool IsFirstPartyCookie(string cookieDomain, string mainHost)
    {
        var cleanCookieDomain = cookieDomain.TrimStart('.');
        var cleanMainHost = mainHost.TrimStart('.');

        return cleanMainHost.Equals(cleanCookieDomain, StringComparison.OrdinalIgnoreCase) ||
               cleanMainHost.EndsWith("." + cleanCookieDomain, StringComparison.OrdinalIgnoreCase) ||
               cleanCookieDomain.EndsWith("." + cleanMainHost, StringComparison.OrdinalIgnoreCase);
    }

    private static bool DetermineBlocksCorrectly(
        List<CookieInfo> beforeConsent,
        List<CookieInfo> afterAccept,
        List<ScriptInfo> scriptsBefore,
        List<ScriptInfo> scriptsAfter)
    {
        var nonEssentialCookiesBefore = beforeConsent.Count(c => c.Category is "analytics" or "marketing");
        var nonEssentialCookiesAfter = afterAccept.Count(c => c.Category is "analytics" or "marketing");

        var trackingScriptsBefore = scriptsBefore.Count(s => s.Category is "analytics" or "marketing");
        var trackingScriptsAfter = scriptsAfter.Count(s => s.Category is "analytics" or "marketing");

        // Banner blocks correctly if there are more tracking resources after accept
        var cookiesBlocked = nonEssentialCookiesBefore < nonEssentialCookiesAfter || nonEssentialCookiesBefore == 0;
        var scriptsBlocked = trackingScriptsBefore < trackingScriptsAfter || trackingScriptsBefore == 0;

        return cookiesBlocked || scriptsBlocked;
    }

    private ScanSummary CalculateSummary(ScanResult result)
    {
        var allCookies = result.CookiesAfterAccept.Count > 0
            ? result.CookiesAfterAccept
            : result.CookiesBeforeConsent;

        var summary = new ScanSummary
        {
            TotalCookies = allCookies.Count,
            Necessary = allCookies.Count(c => c.Category == "necessary"),
            Preferences = allCookies.Count(c => c.Category == "preferences"),
            Analytics = allCookies.Count(c => c.Category == "analytics"),
            Marketing = allCookies.Count(c => c.Category == "marketing"),
            Unknown = allCookies.Count(c => c.Category == "unknown"),
        };

        if (result.HasConsentBanner)
        {
            summary.BlocksCorrectly = result.ConsentBanner?.BlocksBeforeConsent ?? false;
        }

        return summary;
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser != null)
        {
            await _browser.CloseAsync();
            _browser = null;
        }

        _playwright?.Dispose();
        _playwright = null;
    }
}
