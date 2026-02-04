# TDDAB Plan: 05-add-modularity

## Overview
Add selective module execution to the CLI tool. Users can enable/disable: cookies, seo, performance, legislative.

---

## TDDAB-1: ScanModules Model

### 1.1 Tests First (These will FAIL initially)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli.Tests\Models\ScanModulesTests.cs`
```csharp
using CookieScanner.Models;
using FluentAssertions;
using System.Text.Json;
using Xunit;

namespace CookieScannerCli.Tests.Models;

public class ScanModulesTests
{
    [Fact]
    public void ScanModules_AllProperties_ShouldDefaultToTrue()
    {
        var modules = new ScanModules();

        modules.Cookies.Should().BeTrue();
        modules.Seo.Should().BeTrue();
        modules.Performance.Should().BeTrue();
        modules.Legislative.Should().BeTrue();
    }

    [Fact]
    public void ScanModules_ShouldDeserialize_WithAllPropertiesSpecified()
    {
        var json = """{"cookies": false, "seo": true, "performance": false, "legislative": true}""";
        var modules = JsonSerializer.Deserialize<ScanModules>(json);

        modules!.Cookies.Should().BeFalse();
        modules.Seo.Should().BeTrue();
        modules.Performance.Should().BeFalse();
        modules.Legislative.Should().BeTrue();
    }

    [Fact]
    public void ScanModules_ShouldDeserialize_WithPartialProperties()
    {
        var json = """{"cookies": false}""";
        var modules = JsonSerializer.Deserialize<ScanModules>(json);

        modules!.Cookies.Should().BeFalse();
        modules.Seo.Should().BeTrue();      // default
        modules.Performance.Should().BeTrue(); // default
        modules.Legislative.Should().BeTrue(); // default
    }

    [Fact]
    public void ScanModules_ShouldDeserialize_EmptyObject()
    {
        var json = """{}""";
        var modules = JsonSerializer.Deserialize<ScanModules>(json);

        modules!.Cookies.Should().BeTrue();
        modules.Seo.Should().BeTrue();
        modules.Performance.Should().BeTrue();
        modules.Legislative.Should().BeTrue();
    }
}
```

### 1.2 Implementation (Make tests PASS)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScanner\Models\ScanModules.cs`
```csharp
using System.Text.Json.Serialization;

namespace CookieScanner.Models;

public class ScanModules
{
    [JsonPropertyName("cookies")]
    public bool Cookies { get; set; } = true;

    [JsonPropertyName("seo")]
    public bool Seo { get; set; } = true;

    [JsonPropertyName("performance")]
    public bool Performance { get; set; } = true;

    [JsonPropertyName("legislative")]
    public bool Legislative { get; set; } = true;
}
```

### 1.3 Verification (Agent-Optimized)
```bash
Use build-agent to build CookieScannerCli.Tests
→ Expected: ✅ CLEAN (0 errors, 0 warnings)

Use test-agent to run tests for ScanModulesTests
→ Expected: ✅ ALL PASS (4 tests passed)
```

---

## TDDAB-2: ScanRequest Integration

### 2.1 Tests First (These will FAIL initially)

**Update:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli.Tests\Models\ScanRequestTests.cs`

Add these tests after existing tests:
```csharp
    [Fact]
    public void ScanRequest_Modules_ShouldDefaultToAllEnabled()
    {
        var json = """{"url": "https://example.com"}""";
        var request = JsonSerializer.Deserialize<ScanRequest>(json);

        request!.Modules.Should().NotBeNull();
        request.Modules.Cookies.Should().BeTrue();
        request.Modules.Seo.Should().BeTrue();
        request.Modules.Performance.Should().BeTrue();
        request.Modules.Legislative.Should().BeTrue();
    }

    [Fact]
    public void ScanRequest_Modules_ShouldDeserializePartialModules()
    {
        var json = """{"url": "https://example.com", "modules": {"cookies": true, "seo": false}}""";
        var request = JsonSerializer.Deserialize<ScanRequest>(json);

        request!.Modules.Cookies.Should().BeTrue();
        request.Modules.Seo.Should().BeFalse();
        request.Modules.Performance.Should().BeTrue();  // default
        request.Modules.Legislative.Should().BeTrue();  // default
    }

    [Fact]
    public void ScanRequest_Modules_ShouldDeserializeAllDisabled()
    {
        var json = """{"url": "https://example.com", "modules": {"cookies": false, "seo": false, "performance": false, "legislative": false}}""";
        var request = JsonSerializer.Deserialize<ScanRequest>(json);

        request!.Modules.Cookies.Should().BeFalse();
        request.Modules.Seo.Should().BeFalse();
        request.Modules.Performance.Should().BeFalse();
        request.Modules.Legislative.Should().BeFalse();
    }

    [Fact]
    public void ScanRequest_IsModuleEnabled_ShouldRespectFlags()
    {
        var request = new ScanRequest
        {
            Url = "https://example.com",
            Modules = new ScanModules { Seo = false }
        };

        request.IsModuleEnabled("cookies").Should().BeTrue();
        request.IsModuleEnabled("seo").Should().BeFalse();
        request.IsModuleEnabled("performance").Should().BeTrue();
        request.IsModuleEnabled("legislative").Should().BeTrue();
        request.IsModuleEnabled("unknown").Should().BeFalse();
    }
```

### 2.2 Implementation (Make tests PASS)

**Update:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScanner\Models\ScanRequest.cs`
```csharp
using System.Text.Json.Serialization;

namespace CookieScanner.Models;

public class ScanRequest
{
    [JsonPropertyName("url")]
    public required string Url { get; set; }

    [JsonPropertyName("maxPages")]
    public int MaxPages { get; set; } = 100;

    [JsonPropertyName("geminiApiKey")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? GeminiApiKey { get; set; }

    [JsonPropertyName("modules")]
    public ScanModules Modules { get; set; } = new();

    public int GetEffectiveMaxPages() => Math.Clamp(MaxPages, 1, 500);

    public bool IsModuleEnabled(string moduleName) => moduleName.ToLowerInvariant() switch
    {
        "cookies" => Modules.Cookies,
        "seo" => Modules.Seo,
        "performance" => Modules.Performance,
        "legislative" => Modules.Legislative,
        _ => false
    };
}
```

### 2.3 Verification (Agent-Optimized)
```bash
Use build-agent to build CookieScannerCli.Tests
→ Expected: ✅ CLEAN (0 errors, 0 warnings)

Use test-agent to run tests for ScanRequestTests
→ Expected: ✅ ALL PASS (7 tests passed)
```

---

## TDDAB-3: CookieScannerService Module Conditionals

### 3.1 Tests First (These will FAIL initially)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli.Tests\Services\ModuleConditionalTests.cs`
```csharp
using CookieScanner.Models;
using CookieScanner.Services;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Services;

/// <summary>
/// Tests for module conditional behavior in CookieScannerService.
/// These tests verify that disabled modules result in null/empty output.
/// Note: Full browser tests are slow, so we test with invalid URL to verify
/// the module flags are checked before heavy operations.
/// </summary>
public class ModuleConditionalTests
{
    [Fact]
    public async Task ScanAsync_WithAllModulesDisabled_ShouldReturnMinimalResult()
    {
        // Arrange
        await using var service = new CookieScannerService();
        var request = new ScanRequest
        {
            Url = "https://example.com",
            Modules = new ScanModules
            {
                Cookies = false,
                Seo = false,
                Performance = false,
                Legislative = false
            }
        };

        // Act
        var result = await service.ScanAsync(request);

        // Assert - with all modules disabled, only URL and date should be set
        result.Url.Should().Be("https://example.com");
        result.ScanDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        result.Seo.Should().BeNull();
        result.Performance.Should().BeNull();
        result.Legislative.Should().BeNull();
    }

    [Fact]
    public async Task ScanAsync_WithOnlySeoDisabled_ShouldNotPopulateSeoProperty()
    {
        // Arrange
        await using var service = new CookieScannerService();
        var request = new ScanRequest
        {
            Url = "https://example.com",
            MaxPages = 1,
            Modules = new ScanModules
            {
                Cookies = true,
                Seo = false,
                Performance = true,
                Legislative = false
            }
        };

        // Act
        var result = await service.ScanAsync(request);

        // Assert
        result.Seo.Should().BeNull();
        result.Performance.Should().NotBeNull(); // Performance enabled
    }

    [Fact]
    public async Task ScanAsync_WithOnlyPerformanceDisabled_ShouldNotPopulatePerformanceProperty()
    {
        // Arrange
        await using var service = new CookieScannerService();
        var request = new ScanRequest
        {
            Url = "https://example.com",
            MaxPages = 1,
            Modules = new ScanModules
            {
                Cookies = true,
                Seo = true,
                Performance = false,
                Legislative = false
            }
        };

        // Act
        var result = await service.ScanAsync(request);

        // Assert
        result.Performance.Should().BeNull();
        result.Seo.Should().NotBeNull(); // SEO enabled
    }

    [Fact]
    public async Task ScanAsync_WithLegislativeDisabled_ShouldNotPopulateLegislativeProperty_EvenWithApiKey()
    {
        // Arrange
        await using var service = new CookieScannerService();
        var request = new ScanRequest
        {
            Url = "https://example.com",
            GeminiApiKey = "fake-api-key", // Would normally trigger legislative scan
            Modules = new ScanModules
            {
                Cookies = true,
                Seo = false,
                Performance = false,
                Legislative = false // But module is disabled
            }
        };

        // Act
        var result = await service.ScanAsync(request);

        // Assert - Legislative should be null because module is disabled
        result.Legislative.Should().BeNull();
    }

    [Fact]
    public async Task ScanAsync_WithCookiesDisabled_ShouldHaveEmptyCookieLists()
    {
        // Arrange
        await using var service = new CookieScannerService();
        var request = new ScanRequest
        {
            Url = "https://example.com",
            Modules = new ScanModules
            {
                Cookies = false,
                Seo = false,
                Performance = false,
                Legislative = false
            }
        };

        // Act
        var result = await service.ScanAsync(request);

        // Assert - Cookie lists should be empty (default)
        result.CookiesBeforeConsent.Should().BeEmpty();
        result.CookiesAfterAccept.Should().BeEmpty();
        result.CookiesAfterReject.Should().BeEmpty();
        result.HasConsentBanner.Should().BeFalse();
        result.ConsentBanner.Should().BeNull();
    }
}
```

### 3.2 Implementation (Modify orchestration logic)

**Update:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScanner\Services\CookieScannerService.cs`

Changes in `ScanAsync` method:

**Change 1 - Wrap cookie scanning (lines 46-113) with module check:**
```csharp
// After browser initialization, before Phase 1
if (request.Modules.Cookies)
{
    // Phase 1: Get cookies and scripts before any interaction
    // ... existing cookie scanning code (lines 46-113) ...
}
else
{
    // Skip cookie scanning - just load page for other modules
    progress?.Report((30, $"Loading {request.Url}..."));
    await page.GotoAsync(request.Url, new PageGotoOptions
    {
        WaitUntil = WaitUntilState.DOMContentLoaded,
        Timeout = 15000
    });
}
```

**Change 2 - Wrap SEO crawl (lines 115-119) with module check:**
```csharp
// SEO & Performance Crawl Analysis
if (request.Modules.Seo || request.Modules.Performance)
{
    progress?.Report((55, "Starting SEO & Performance analysis..."));
    var maxPages = request.GetEffectiveMaxPages();
    var (seo, performance) = await _seoCrawler.CrawlAsync(page, request.Url, maxPages, progress);

    if (request.Modules.Seo)
        result.Seo = seo;

    if (request.Modules.Performance)
        result.Performance = performance;
}
```

**Change 3 - Wrap legislative scan (lines 122-137) with module check:**
```csharp
// Legislative Compliance Scan (requires Gemini API key AND module enabled)
if (request.Modules.Legislative && !string.IsNullOrEmpty(request.GeminiApiKey))
{
    // ... existing legislative code ...
}
```

### 3.3 Full Updated Method

**Update:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScanner\Services\CookieScannerService.cs`

Replace `ScanAsync` method with:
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
        progress?.Report((10, "Validating input..."));

        if (!Uri.TryCreate(request.Url, UriKind.Absolute, out var uri))
        {
            result.Error = "Invalid URL format";
            return result;
        }

        progress?.Report((20, "Starting browser..."));
        await InitializeBrowserAsync();

        var context = await _browser!.NewContextAsync(new BrowserNewContextOptions
        {
            UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36"
        });

        var page = await context.NewPageAsync();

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

            progress?.Report((50, "Calculating cookie summary..."));
            result.Summary = CalculateSummary(result);
        }
        else
        {
            // Skip cookie scanning - just load page for other modules
            progress?.Report((30, $"Loading {request.Url}..."));
            await page.GotoAsync(request.Url, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = 15000
            });
        }

        // SEO & Performance Crawl Analysis
        if (request.Modules.Seo || request.Modules.Performance)
        {
            progress?.Report((55, "Starting SEO & Performance analysis..."));
            var maxPages = request.GetEffectiveMaxPages();
            var (seo, performance) = await _seoCrawler.CrawlAsync(page, request.Url, maxPages, progress);

            if (request.Modules.Seo)
                result.Seo = seo;

            if (request.Modules.Performance)
                result.Performance = performance;
        }

        // Legislative Compliance Scan (requires Gemini API key AND module enabled)
        if (request.Modules.Legislative && !string.IsNullOrEmpty(request.GeminiApiKey))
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

        await context.CloseAsync();
    }
    catch (Exception ex)
    {
        result.Error = ex.Message;
    }

    return result;
}
```

### 3.4 Verification (Agent-Optimized)
```bash
Use build-agent to build CookieScanner
→ Expected: ✅ CLEAN (0 errors, 0 warnings)

Use build-agent to build CookieScannerCli.Tests
→ Expected: ✅ CLEAN (0 errors, 0 warnings)

Use test-agent to run tests for ModuleConditionalTests
→ Expected: ✅ ALL PASS (5 tests passed)

Use test-agent to run all tests
→ Expected: ✅ ALL PASS (130+ tests passed)
```

---

## Summary

| TDDAB | Description | Tests |
|-------|-------------|-------|
| 1 | ScanModules model | 4 |
| 2 | ScanRequest integration | 4 new (7 total) |
| 3 | CookieScannerService conditionals | 5 new |

**Total new tests:** 13
**Files to create:** 2 (ScanModules.cs, ModuleConditionalTests.cs)
**Files to modify:** 3 (ScanRequest.cs, ScanRequestTests.cs, CookieScannerService.cs)
