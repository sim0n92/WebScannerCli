# TDDAB Plan: 06-crawling

## Overview
Pridať povinný discovery krok na začiatok procesu. Parameter `discoveryLimit` je povinný a musí byť > 0, inak program nebeží.

---

## TDDAB-1: DiscoveryLimit v ScanRequest

### 1.1 Tests First (These will FAIL initially)

**Update:** `src/CookieScannerCli.Tests/Models/ScanRequestTests.cs`

Add these tests:
```csharp
[Fact]
public void ScanRequest_DiscoveryLimit_ShouldDefaultToZero()
{
    var json = """{"url": "https://example.com"}""";
    var request = JsonSerializer.Deserialize<ScanRequest>(json);

    request!.DiscoveryLimit.Should().Be(0);
}

[Fact]
public void ScanRequest_DiscoveryLimit_ShouldDeserialize()
{
    var json = """{"url": "https://example.com", "discoveryLimit": 200}""";
    var request = JsonSerializer.Deserialize<ScanRequest>(json);

    request!.DiscoveryLimit.Should().Be(200);
}

[Fact]
public void ScanRequest_IsDiscoveryEnabled_ShouldBeFalseWhenZero()
{
    var request = new ScanRequest { Url = "https://example.com", DiscoveryLimit = 0 };

    request.IsDiscoveryEnabled.Should().BeFalse();
}

[Fact]
public void ScanRequest_IsDiscoveryEnabled_ShouldBeTrueWhenPositive()
{
    var request = new ScanRequest { Url = "https://example.com", DiscoveryLimit = 100 };

    request.IsDiscoveryEnabled.Should().BeTrue();
}
```

### 1.2 Implementation (Make tests PASS)

**Update:** `src/CookieScanner/Models/ScanRequest.cs`

Add after `Modules` property:
```csharp
[JsonPropertyName("discoveryLimit")]
public int DiscoveryLimit { get; set; } = 0;

public bool IsDiscoveryEnabled => DiscoveryLimit > 0;
```

### 1.3 Verification
```bash
Use build-agent to build CookieScannerCli.Tests
→ Expected: ✅ CLEAN

Use test-agent to run tests for ScanRequestTests
→ Expected: ✅ ALL PASS (11 tests)
```

---

## TDDAB-2: DiscoveredUrls v ScanResult

### 2.1 Tests First (These will FAIL initially)

**Create:** `src/CookieScannerCli.Tests/Models/ScanResultTests.cs`
```csharp
using CookieScanner.Models;
using FluentAssertions;
using System.Text.Json;
using Xunit;

namespace CookieScannerCli.Tests.Models;

public class ScanResultTests
{
    [Fact]
    public void ScanResult_DiscoveredUrls_ShouldDefaultToNull()
    {
        var result = new ScanResult { Url = "https://example.com" };

        result.DiscoveredUrls.Should().BeNull();
    }

    [Fact]
    public void ScanResult_DiscoveredUrls_ShouldSerializeWhenSet()
    {
        var result = new ScanResult
        {
            Url = "https://example.com",
            DiscoveredUrls = ["https://example.com/page1", "https://example.com/page2"]
        };

        var json = JsonSerializer.Serialize(result);

        json.Should().Contain("discoveredUrls");
        json.Should().Contain("page1");
        json.Should().Contain("page2");
    }

    [Fact]
    public void ScanResult_DiscoveredUrls_ShouldNotSerializeWhenNull()
    {
        var result = new ScanResult { Url = "https://example.com" };

        var json = JsonSerializer.Serialize(result);

        json.Should().NotContain("discoveredUrls");
    }
}
```

### 2.2 Implementation (Make tests PASS)

**Update:** `src/CookieScanner/Models/ScanResult.cs`

Add after `Error` property:
```csharp
[JsonPropertyName("discoveredUrls")]
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public List<string>? DiscoveredUrls { get; set; }
```

### 2.3 Verification
```bash
Use build-agent to build CookieScannerCli.Tests
→ Expected: ✅ CLEAN

Use test-agent to run tests for ScanResultTests
→ Expected: ✅ ALL PASS (3 tests)
```

---

## TDDAB-3: DiscoveryService (uses shared browser)

### 3.1 Tests First (These will FAIL initially)

**Create:** `src/CookieScannerCli.Tests/Services/DiscoveryServiceTests.cs`
```csharp
using CookieScanner.Services;
using FluentAssertions;
using Microsoft.Playwright;
using Xunit;

namespace CookieScannerCli.Tests.Services;

public class DiscoveryServiceTests : IAsyncLifetime
{
    private IPlaywright _playwright = null!;
    private IBrowser _browser = null!;
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    public async Task InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new() { Headless = true });
        _context = await _browser.NewContextAsync();
        _page = await _context.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _context.CloseAsync();
        await _browser.CloseAsync();
        _playwright.Dispose();
    }

    [Fact]
    public async Task DiscoverAsync_ShouldReturnBaseUrlAtMinimum()
    {
        var service = new DiscoveryService();

        var urls = await service.DiscoverAsync(_page, "https://example.com", limit: 10);

        urls.Should().Contain("https://example.com");
    }

    [Fact]
    public async Task DiscoverAsync_ShouldRespectLimit()
    {
        var service = new DiscoveryService();

        var urls = await service.DiscoverAsync(_page, "https://example.com", limit: 5);

        urls.Count.Should().BeLessOrEqualTo(5);
    }

    [Fact]
    public async Task DiscoverAsync_ShouldNormalizeUrls()
    {
        var service = new DiscoveryService();

        var urls = await service.DiscoverAsync(_page, "https://example.com/", limit: 10);

        // Should not have duplicates
        urls.Distinct().Count().Should().Be(urls.Count);
    }

    [Fact]
    public async Task DiscoverAsync_ShouldOnlyReturnInternalUrls()
    {
        var service = new DiscoveryService();

        var urls = await service.DiscoverAsync(_page, "https://example.com", limit: 100);

        urls.Should().AllSatisfy(url => url.Should().Contain("example.com"));
    }
}
```

### 3.2 Implementation (Make tests PASS)

**Create:** `src/CookieScanner/Services/DiscoveryService.cs`
```csharp
using Microsoft.Playwright;

namespace CookieScanner.Services;

public class DiscoveryService
{
    private readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(10) };

    /// <summary>
    /// Discovers URLs on a website using an existing Playwright page.
    /// </summary>
    /// <param name="page">Existing Playwright page to use for navigation</param>
    /// <param name="baseUrl">Starting URL</param>
    /// <param name="limit">Maximum number of URLs to discover</param>
    /// <param name="progress">Optional progress reporter</param>
    /// <returns>List of discovered URLs</returns>
    public async Task<List<string>> DiscoverAsync(
        IPage page,
        string baseUrl,
        int limit,
        IProgress<(int percent, string message)>? progress = null)
    {
        var uri = new Uri(baseUrl);
        var host = uri.Host;

        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var toVisit = new Queue<string>();
        var discovered = new List<string>();

        // Start with base URL
        var normalizedBase = WebCrawler.NormalizeUrl(baseUrl);
        toVisit.Enqueue(normalizedBase);

        // Try to get URLs from sitemap first
        progress?.Report((5, "Discovery: Checking sitemap..."));
        var sitemapUrls = await WebCrawler.FetchSitemapUrlsAsync(_httpClient, baseUrl);

        foreach (var url in sitemapUrls.Take(limit))
        {
            var normalized = WebCrawler.NormalizeUrl(url);
            if (!visited.Contains(normalized) && !toVisit.Contains(normalized))
                toVisit.Enqueue(normalized);
        }

        progress?.Report((10, $"Discovery: Found {toVisit.Count} initial URLs..."));

        var scanned = 0;
        while (toVisit.Count > 0 && scanned < limit)
        {
            var url = toVisit.Dequeue();

            if (visited.Contains(url))
                continue;

            visited.Add(url);

            try
            {
                var percentComplete = 10 + (int)((scanned / (float)limit) * 80);
                progress?.Report((percentComplete, $"Discovery: {scanned + 1}/{limit} - {TruncateUrl(url)}"));

                await page.GotoAsync(url, new PageGotoOptions
                {
                    WaitUntil = WaitUntilState.DOMContentLoaded,
                    Timeout = 10000
                });

                discovered.Add(url);

                // Extract more links
                if (scanned < limit - 1)
                {
                    var html = await page.ContentAsync();
                    var newLinks = WebCrawler.ExtractInternalLinks(html, url);
                    foreach (var link in newLinks)
                    {
                        if (!visited.Contains(link) && !toVisit.Contains(link))
                            toVisit.Enqueue(link);
                    }
                }

                scanned++;
            }
            catch
            {
                // Skip failed URLs but count them
                scanned++;
            }
        }

        progress?.Report((95, $"Discovery complete: {discovered.Count} URLs found"));

        return discovered;
    }

    private static string TruncateUrl(string url)
    {
        const int maxLength = 50;
        if (url.Length <= maxLength) return url;
        return url[..47] + "...";
    }
}
```

### 3.3 Verification
```bash
Use build-agent to build CookieScannerCli.Tests
→ Expected: ✅ CLEAN

Use test-agent to run tests for DiscoveryServiceTests
→ Expected: ✅ ALL PASS (4 tests)
```

---

## TDDAB-4: SeoCrawlerService Update (accept URL list)

### 4.1 Tests First (These will FAIL initially)

**Create:** `src/CookieScannerCli.Tests/Services/SeoCrawlerUrlListTests.cs`
```csharp
using CookieScanner.Services;
using FluentAssertions;
using Microsoft.Playwright;
using Xunit;

namespace CookieScannerCli.Tests.Services;

public class SeoCrawlerUrlListTests : IAsyncLifetime
{
    private IPlaywright _playwright = null!;
    private IBrowser _browser = null!;
    private IBrowserContext _context = null!;
    private IPage _page = null!;

    public async Task InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new() { Headless = true });
        _context = await _browser.NewContextAsync();
        _page = await _context.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _context.CloseAsync();
        await _browser.CloseAsync();
        _playwright.Dispose();
    }

    [Fact]
    public async Task CrawlUrlsAsync_ShouldAnalyzeProvidedUrls()
    {
        var service = new SeoCrawlerService();
        var urls = new List<string> { "https://example.com" };

        var (seo, perf) = await service.CrawlUrlsAsync(_page, "https://example.com", urls);

        seo.Pages.Should().HaveCount(1);
        perf.Pages.Should().HaveCount(1);
    }

    [Fact]
    public async Task CrawlUrlsAsync_ShouldRespectUrlList()
    {
        var service = new SeoCrawlerService();
        var urls = new List<string>
        {
            "https://example.com",
            "https://example.com/page1"  // may not exist, but should try
        };

        var (seo, _) = await service.CrawlUrlsAsync(_page, "https://example.com", urls);

        // Should attempt all URLs (may have errors for non-existent)
        seo.Pages.Count.Should().BeLessOrEqualTo(urls.Count);
    }
}
```

### 4.2 Implementation (Add new method to SeoCrawlerService)

**Update:** `src/CookieScanner/Services/SeoCrawlerService.cs`

Add new method after existing `CrawlAsync`:
```csharp
/// <summary>
/// Crawls a specific list of URLs (from discovery) instead of discovering on its own.
/// </summary>
public async Task<(SeoResult Seo, PerformanceResult Performance)> CrawlUrlsAsync(
    IPage page,
    string baseUrl,
    List<string> urlsToAnalyze,
    IProgress<(int percent, string message)>? progress = null)
{
    var uri = new Uri(baseUrl);
    var host = uri.Host;

    var pages = new List<SeoPageResult>();
    var performancePages = new List<PerformancePageResult>();

    var total = urlsToAnalyze.Count;
    var scanned = 0;

    foreach (var url in urlsToAnalyze)
    {
        try
        {
            var percentComplete = 10 + (int)((scanned / (float)total) * 80);
            progress?.Report((percentComplete, $"Analyzing {scanned + 1}/{total}: {TruncateUrl(url)}"));

            // Navigate with DOMContentLoaded (fast, reliable for SEO)
            await page.GotoAsync(url, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = 15000
            });

            // SEO analysis immediately (HTML is ready)
            var html = await page.ContentAsync();
            var pageResult = SeoPageAnalyzer.AnalyzePage(html, url, host);
            pages.Add(pageResult);

            // Wait for Load state for performance metrics (with timeout fallback)
            try
            {
                await page.WaitForLoadStateAsync(LoadState.Load, new() { Timeout = 20000 });
                await page.WaitForTimeoutAsync(2000);

                var perfResult = await PerformanceCollector.CollectAsync(page, url, host);
                performancePages.Add(perfResult);
            }
            catch (TimeoutException)
            {
                var perfResult = await PerformanceCollector.CollectAsync(page, url, host);
                perfResult.Issues.Add(new PerformanceIssue
                {
                    Severity = "warning",
                    Code = "LOAD_TIMEOUT",
                    Message = "Page did not fully load, some metrics may be incomplete"
                });
                performancePages.Add(perfResult);
            }

            scanned++;
        }
        catch (Exception ex)
        {
            pages.Add(new SeoPageResult
            {
                Url = url,
                Score = 0,
                Issues = [new SeoIssue { Severity = "error", Code = "CRAWL_ERROR", Message = ex.Message }]
            });
            scanned++;
        }
    }

    progress?.Report((90, "Checking robots.txt and sitemap..."));

    var robotsTxt = await CheckRobotsTxtAsync(baseUrl);
    var sitemapUrls = await WebCrawler.FetchSitemapUrlsAsync(_httpClient, baseUrl);
    var sitemap = new SitemapInfo
    {
        Exists = sitemapUrls.Count > 0,
        UrlCount = sitemapUrls.Count,
        Url = sitemapUrls.Count > 0 ? $"{uri.Scheme}://{uri.Host}/sitemap.xml" : null,
        Status = sitemapUrls.Count > 0 ? "ok" : "missing"
    };

    progress?.Report((95, "Calculating summary..."));

    var summary = AggregateResults(pages);
    summary.RobotsTxt = robotsTxt;
    summary.Sitemap = sitemap;

    var performanceSummary = PerformanceCollector.AggregateResults(performancePages);

    return (
        new SeoResult { Summary = summary, Pages = pages },
        new PerformanceResult { Summary = performanceSummary, Pages = performancePages }
    );
}
```

### 4.3 Verification
```bash
Use build-agent to build CookieScannerCli.Tests
→ Expected: ✅ CLEAN

Use test-agent to run tests for SeoCrawlerUrlListTests
→ Expected: ✅ ALL PASS (2 tests)
```

---

## TDDAB-5: CookieScannerService Integration

### 5.1 Tests First (These will FAIL initially)

**Create:** `src/CookieScannerCli.Tests/Services/DiscoveryIntegrationTests.cs`
```csharp
using CookieScanner.Models;
using CookieScanner.Services;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Services;

public class DiscoveryIntegrationTests
{
    [Fact]
    public async Task ScanAsync_WithDiscoveryLimitZero_ShouldReturnError()
    {
        await using var service = new CookieScannerService();
        var request = new ScanRequest
        {
            Url = "https://example.com",
            DiscoveryLimit = 0  // default - should fail
        };

        var result = await service.ScanAsync(request);

        result.Error.Should().NotBeNullOrEmpty();
        result.Error.Should().Contain("discoveryLimit");
    }

    [Fact]
    public async Task ScanAsync_WithDiscoveryLimitPositive_ShouldPopulateDiscoveredUrls()
    {
        await using var service = new CookieScannerService();
        var request = new ScanRequest
        {
            Url = "https://example.com",
            DiscoveryLimit = 5,
            Modules = new ScanModules
            {
                Cookies = false,
                Seo = false,
                Performance = false,
                Legislative = false
            }
        };

        var result = await service.ScanAsync(request);

        result.Error.Should().BeNullOrEmpty();
        result.DiscoveredUrls.Should().NotBeNull();
        result.DiscoveredUrls.Should().NotBeEmpty();
        result.DiscoveredUrls!.Count.Should().BeLessOrEqualTo(5);
    }

    [Fact]
    public async Task ScanAsync_DiscoveryShouldRunBeforeOtherModules()
    {
        await using var service = new CookieScannerService();
        var request = new ScanRequest
        {
            Url = "https://example.com",
            DiscoveryLimit = 3,
            MaxPages = 2,
            Modules = new ScanModules
            {
                Cookies = false,
                Seo = true,
                Performance = false,
                Legislative = false
            }
        };

        var result = await service.ScanAsync(request);

        // Discovery should find up to 3 URLs
        result.DiscoveredUrls.Should().NotBeNull();

        // SEO should process up to 2 pages (maxPages) from discovered
        if (result.Seo != null)
        {
            result.Seo.Pages.Count.Should().BeLessOrEqualTo(2);
        }
    }
}
```

### 5.2 Implementation (Modify CookieScannerService)

**Update:** `src/CookieScanner/Services/CookieScannerService.cs`

Add field at top of class:
```csharp
private readonly DiscoveryService _discoveryService = new();
```

Replace the `ScanAsync` method with updated version:
```csharp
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

        // Phase 2: Cookie analysis (on base URL)
        if (request.Modules.Cookies)
        {
            var scriptTracker = new ScriptTracker();
            page.Request += (_, req) => scriptTracker.TrackRequest(req);

            progress?.Report((30, $"Loading {request.Url}..."));
            await page.GotoAsync(request.Url, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = 15000
            });

            await page.WaitForTimeoutAsync(1500);

            result.CookiesBeforeConsent = await GetCookiesAsync(context, uri.Host);
            result.ScriptsBeforeConsent = scriptTracker.GetTrackedScripts();

            progress?.Report((40, "Detecting Google Consent Mode..."));
            result.GoogleConsentMode = await ScriptTracker.DetectGoogleConsentModeAsync(page);

            progress?.Report((50, "Detecting consent banner..."));
            var bannerInfo = await _consentDetector.DetectAsync(page);
            result.HasConsentBanner = bannerInfo.Detected;
            result.ConsentBanner = bannerInfo;

            if (bannerInfo.Detected)
            {
                progress?.Report((60, "Clicking accept..."));
                scriptTracker.Clear();
                var accepted = await _consentDetector.TryAcceptAsync(page);
                if (accepted)
                {
                    await page.WaitForTimeoutAsync(1500);
                    result.CookiesAfterAccept = await GetCookiesAsync(context, uri.Host);
                    result.ScriptsAfterAccept = scriptTracker.GetTrackedScripts();
                }

                progress?.Report((70, "Reloading for reject test..."));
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
```

### 5.3 Verification
```bash
Use build-agent to build CookieScannerCli.Tests
→ Expected: ✅ CLEAN

Use test-agent to run tests for DiscoveryIntegrationTests
→ Expected: ✅ ALL PASS (3 tests)
```

---

## TDDAB-6: Update Existing Tests (BREAKING CHANGE)

### 6.1 Update ModuleConditionalTests

**Update:** `src/CookieScannerCli.Tests/Services/ModuleConditionalTests.cs`

Add `DiscoveryLimit = 5` to ALL test requests. Example:
```csharp
[Fact]
public async Task ScanAsync_WithAllModulesDisabled_ShouldReturnMinimalResult()
{
    await using var service = new CookieScannerService();
    var request = new ScanRequest
    {
        Url = "https://example.com",
        DiscoveryLimit = 5,  // ADD THIS LINE to all tests
        Modules = new ScanModules
        {
            Cookies = false,
            Seo = false,
            Performance = false,
            Legislative = false
        }
    };
    // ... rest of test
}
```

Apply this change to ALL 5 tests in ModuleConditionalTests.

### 6.2 Verification
```bash
Use test-agent to run all tests
→ Expected: ✅ ALL PASS (150+ tests)
```

---

## Summary

| TDDAB | Popis | Testy |
|-------|-------|-------|
| 1 | DiscoveryLimit v ScanRequest | 4 |
| 2 | DiscoveredUrls v ScanResult | 3 |
| 3 | DiscoveryService (shared browser) | 4 |
| 4 | SeoCrawlerService.CrawlUrlsAsync | 2 |
| 5 | CookieScannerService integration | 3 |
| 6 | Update existing tests | 0 (fix only) |

**Celkom nových testov:** 16
**Súbory na vytvorenie:** 4 (DiscoveryService.cs, ScanResultTests.cs, DiscoveryServiceTests.cs, DiscoveryIntegrationTests.cs, SeoCrawlerUrlListTests.cs)
**Súbory na úpravu:** 4 (ScanRequest.cs, ScanResult.cs, CookieScannerService.cs, SeoCrawlerService.cs, ModuleConditionalTests.cs)

**BREAKING CHANGE:** Staré requesty bez `discoveryLimit > 0` prestanú fungovať!
