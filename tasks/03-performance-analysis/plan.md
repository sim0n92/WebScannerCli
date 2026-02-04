# TDDAB Plan: Performance Analysis

**Feature:** 03-performance-analysis
**Status:** 🟡 PENDING REVIEW

## Overview
Rozšíriť existujúci scanner o performance analýzu s Core Web Vitals.

**Input:** (bez zmeny)
```json
{
  "url": "https://example.com",
  "maxPages": 100
}
```

**Output:** (rozšírenie o performance)
```json
{
  "cookies": { ... },
  "seo": { ... },
  "performance": {
    "summary": { "averageScore": 75, "pagesAnalyzed": 10 },
    "pages": [{ "url": "/", "score": 80, "lcp": 2100, "cls": 0.05 }]
  }
}
```

---

## TDDAB-1: Performance Models

### 1.1 Tests First

**Create:** `src/CookieScannerCli.Tests/Models/PerformanceModelsTests.cs`
```csharp
using CookieScanner.Models;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Models;

public class PerformanceModelsTests
{
    [Fact]
    public void WebVitalMetrics_ShouldStoreAllMetrics()
    {
        var metrics = new WebVitalMetrics
        {
            LCP = 2500,
            CLS = 0.1,
            FCP = 1200,
            TTFB = 300,
            TBT = 150,
            INP = 200
        };

        metrics.LCP.Should().Be(2500);
        metrics.CLS.Should().Be(0.1);
        metrics.TBT.Should().Be(150);
    }

    [Fact]
    public void PerformancePageResult_ShouldHaveUrlAndScore()
    {
        var page = new PerformancePageResult
        {
            Url = "https://example.com",
            Score = 85
        };

        page.Url.Should().Be("https://example.com");
        page.Score.Should().Be(85);
    }

    [Fact]
    public void ResourceMetrics_ShouldTrackSizes()
    {
        var resources = new ResourceMetrics
        {
            TotalRequests = 45,
            TotalSize = 1500000,
            JsSize = 800000,
            CssSize = 100000,
            ImageSize = 500000,
            FontSize = 50000,
            OtherSize = 50000
        };

        resources.TotalRequests.Should().Be(45);
        resources.TotalSize.Should().Be(1500000);
    }

    [Theory]
    [InlineData(2500, "good")]        // LCP <= 2500ms
    [InlineData(4000, "needs-improvement")]  // 2500 < LCP <= 4000
    [InlineData(5000, "poor")]        // LCP > 4000
    public void LcpStatus_ShouldReflectThresholds(double lcp, string expectedStatus)
    {
        var status = WebVitalMetrics.GetLcpStatus(lcp);
        status.Should().Be(expectedStatus);
    }

    [Theory]
    [InlineData(0.1, "good")]         // CLS <= 0.1
    [InlineData(0.25, "needs-improvement")]  // 0.1 < CLS <= 0.25
    [InlineData(0.5, "poor")]         // CLS > 0.25
    public void ClsStatus_ShouldReflectThresholds(double cls, string expectedStatus)
    {
        var status = WebVitalMetrics.GetClsStatus(cls);
        status.Should().Be(expectedStatus);
    }

    [Theory]
    [InlineData(200, "good")]         // INP <= 200ms
    [InlineData(500, "needs-improvement")]  // 200 < INP <= 500
    [InlineData(800, "poor")]         // INP > 500
    public void InpStatus_ShouldReflectThresholds(double inp, string expectedStatus)
    {
        var status = WebVitalMetrics.GetInpStatus(inp);
        status.Should().Be(expectedStatus);
    }
}
```

### 1.2 Implementation

**Create:** `src/CookieScanner/Models/PerformanceModels.cs`
```csharp
using System.Text.Json.Serialization;

namespace CookieScanner.Models;

/// <summary>
/// Complete performance result for entire website
/// </summary>
public class PerformanceResult
{
    [JsonPropertyName("summary")]
    public PerformanceSummary Summary { get; set; } = new();

    [JsonPropertyName("pages")]
    public List<PerformancePageResult> Pages { get; set; } = [];
}

/// <summary>
/// Aggregated performance summary
/// </summary>
public class PerformanceSummary
{
    [JsonPropertyName("averageScore")]
    public int AverageScore { get; set; }

    [JsonPropertyName("pagesAnalyzed")]
    public int PagesAnalyzed { get; set; }

    [JsonPropertyName("coreWebVitals")]
    public CoreWebVitalsSummary CoreWebVitals { get; set; } = new();
}

public class CoreWebVitalsSummary
{
    [JsonPropertyName("lcp")]
    public MetricSummary LCP { get; set; } = new();

    [JsonPropertyName("cls")]
    public MetricSummary CLS { get; set; } = new();

    [JsonPropertyName("inp")]
    public MetricSummary INP { get; set; } = new();

    [JsonPropertyName("fcp")]
    public MetricSummary FCP { get; set; } = new();

    [JsonPropertyName("ttfb")]
    public MetricSummary TTFB { get; set; } = new();

    [JsonPropertyName("tbt")]
    public MetricSummary TBT { get; set; } = new();
}

public class MetricSummary
{
    [JsonPropertyName("average")]
    public double Average { get; set; }

    [JsonPropertyName("min")]
    public double Min { get; set; }

    [JsonPropertyName("max")]
    public double Max { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "unknown";
}

/// <summary>
/// Performance result for single page
/// </summary>
public class PerformancePageResult
{
    [JsonPropertyName("url")]
    public required string Url { get; set; }

    [JsonPropertyName("score")]
    public int Score { get; set; }

    [JsonPropertyName("metrics")]
    public WebVitalMetrics Metrics { get; set; } = new();

    [JsonPropertyName("resources")]
    public ResourceMetrics Resources { get; set; } = new();

    [JsonPropertyName("issues")]
    public List<PerformanceIssue> Issues { get; set; } = [];
}

/// <summary>
/// Core Web Vitals and additional metrics
/// </summary>
public class WebVitalMetrics
{
    [JsonPropertyName("lcp")]
    public double? LCP { get; set; }  // ms

    [JsonPropertyName("cls")]
    public double? CLS { get; set; }  // score 0-1

    [JsonPropertyName("inp")]
    public double? INP { get; set; }  // ms

    [JsonPropertyName("fcp")]
    public double? FCP { get; set; }  // ms

    [JsonPropertyName("ttfb")]
    public double? TTFB { get; set; }  // ms

    [JsonPropertyName("tbt")]
    public double? TBT { get; set; }  // ms

    [JsonPropertyName("domContentLoaded")]
    public double? DomContentLoaded { get; set; }  // ms

    [JsonPropertyName("pageLoadTime")]
    public double? PageLoadTime { get; set; }  // ms

    // Static methods for status evaluation
    public static string GetLcpStatus(double lcp) => lcp switch
    {
        <= 2500 => "good",
        <= 4000 => "needs-improvement",
        _ => "poor"
    };

    public static string GetClsStatus(double cls) => cls switch
    {
        <= 0.1 => "good",
        <= 0.25 => "needs-improvement",
        _ => "poor"
    };

    public static string GetInpStatus(double inp) => inp switch
    {
        <= 200 => "good",
        <= 500 => "needs-improvement",
        _ => "poor"
    };

    public static string GetFcpStatus(double fcp) => fcp switch
    {
        <= 1800 => "good",
        <= 3000 => "needs-improvement",
        _ => "poor"
    };

    public static string GetTtfbStatus(double ttfb) => ttfb switch
    {
        <= 800 => "good",
        <= 1800 => "needs-improvement",
        _ => "poor"
    };

    public static string GetTbtStatus(double tbt) => tbt switch
    {
        <= 200 => "good",
        <= 600 => "needs-improvement",
        _ => "poor"
    };
}

/// <summary>
/// Resource loading metrics
/// </summary>
public class ResourceMetrics
{
    [JsonPropertyName("totalRequests")]
    public int TotalRequests { get; set; }

    [JsonPropertyName("totalSize")]
    public long TotalSize { get; set; }  // bytes

    [JsonPropertyName("jsSize")]
    public long JsSize { get; set; }

    [JsonPropertyName("jsCount")]
    public int JsCount { get; set; }

    [JsonPropertyName("cssSize")]
    public long CssSize { get; set; }

    [JsonPropertyName("cssCount")]
    public int CssCount { get; set; }

    [JsonPropertyName("imageSize")]
    public long ImageSize { get; set; }

    [JsonPropertyName("imageCount")]
    public int ImageCount { get; set; }

    [JsonPropertyName("fontSize")]
    public long FontSize { get; set; }

    [JsonPropertyName("fontCount")]
    public int FontCount { get; set; }

    [JsonPropertyName("otherSize")]
    public long OtherSize { get; set; }

    [JsonPropertyName("otherCount")]
    public int OtherCount { get; set; }

    [JsonPropertyName("thirdPartyRequests")]
    public int ThirdPartyRequests { get; set; }

    [JsonPropertyName("thirdPartySize")]
    public long ThirdPartySize { get; set; }
}

public class PerformanceIssue
{
    [JsonPropertyName("severity")]
    public required string Severity { get; set; }

    [JsonPropertyName("code")]
    public required string Code { get; set; }

    [JsonPropertyName("message")]
    public required string Message { get; set; }

    [JsonPropertyName("metric")]
    public string? Metric { get; set; }

    [JsonPropertyName("value")]
    public double? Value { get; set; }

    [JsonPropertyName("threshold")]
    public double? Threshold { get; set; }
}
```

### 1.3 Verification
```
Use build-agent to build CookieScannerCli.sln
→ Expected: ✅ CLEAN (0 errors, 0 warnings)

Use test-agent to run tests for PerformanceModelsTests
→ Expected: ✅ ALL PASS (9 tests passed)
```

---

## TDDAB-2: Performance Analyzer (JS Injection)

### 2.1 Tests First

**Create:** `src/CookieScannerCli.Tests/Services/PerformanceAnalyzerTests.cs`
```csharp
using CookieScanner.Models;
using CookieScanner.Services;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Services;

public class PerformanceAnalyzerTests
{
    [Fact]
    public void CalculateScore_WithAllGood_ShouldReturn100()
    {
        var metrics = new WebVitalMetrics
        {
            LCP = 2000,   // good
            CLS = 0.05,   // good
            FCP = 1500,   // good
            TTFB = 500,   // good
            TBT = 100,    // good
            INP = 150     // good
        };

        var score = PerformanceAnalyzer.CalculateScore(metrics);
        score.Should().Be(100);
    }

    [Fact]
    public void CalculateScore_WithAllPoor_ShouldReturnLowScore()
    {
        var metrics = new WebVitalMetrics
        {
            LCP = 6000,   // poor
            CLS = 0.5,    // poor
            FCP = 5000,   // poor
            TTFB = 3000,  // poor
            TBT = 1000,   // poor
            INP = 800     // poor
        };

        var score = PerformanceAnalyzer.CalculateScore(metrics);
        score.Should().BeLessThan(30);
    }

    [Fact]
    public void CalculateScore_WithMixedMetrics_ShouldReturnMediumScore()
    {
        var metrics = new WebVitalMetrics
        {
            LCP = 3000,   // needs-improvement
            CLS = 0.15,   // needs-improvement
            FCP = 2000,   // needs-improvement
            TTFB = 1000,  // needs-improvement
            TBT = 400,    // needs-improvement
            INP = 350     // needs-improvement
        };

        var score = PerformanceAnalyzer.CalculateScore(metrics);
        score.Should().BeInRange(40, 70);
    }

    [Fact]
    public void CollectIssues_WithSlowLcp_ShouldAddWarning()
    {
        var metrics = new WebVitalMetrics { LCP = 3500 };
        var issues = PerformanceAnalyzer.CollectIssues(metrics, new ResourceMetrics());

        issues.Should().Contain(i => i.Code == "SLOW_LCP" && i.Severity == "warning");
    }

    [Fact]
    public void CollectIssues_WithPoorLcp_ShouldAddError()
    {
        var metrics = new WebVitalMetrics { LCP = 5000 };
        var issues = PerformanceAnalyzer.CollectIssues(metrics, new ResourceMetrics());

        issues.Should().Contain(i => i.Code == "SLOW_LCP" && i.Severity == "error");
    }

    [Fact]
    public void CollectIssues_WithHighCls_ShouldAddWarning()
    {
        var metrics = new WebVitalMetrics { CLS = 0.2 };
        var issues = PerformanceAnalyzer.CollectIssues(metrics, new ResourceMetrics());

        issues.Should().Contain(i => i.Code == "HIGH_CLS");
    }

    [Fact]
    public void CollectIssues_WithLargeJs_ShouldAddWarning()
    {
        var resources = new ResourceMetrics { JsSize = 1_500_000 };  // 1.5MB
        var issues = PerformanceAnalyzer.CollectIssues(new WebVitalMetrics(), resources);

        issues.Should().Contain(i => i.Code == "LARGE_JS");
    }

    [Fact]
    public void CollectIssues_WithManyRequests_ShouldAddWarning()
    {
        var resources = new ResourceMetrics { TotalRequests = 120 };
        var issues = PerformanceAnalyzer.CollectIssues(new WebVitalMetrics(), resources);

        issues.Should().Contain(i => i.Code == "TOO_MANY_REQUESTS");
    }

    [Fact]
    public void GetWebVitalsScript_ShouldReturnValidJavaScript()
    {
        var script = PerformanceAnalyzer.GetWebVitalsScript;

        script.Should().NotBeNullOrEmpty();
        script.Should().Contain("PerformanceObserver");
        script.Should().Contain("largest-contentful-paint");
        script.Should().Contain("layout-shift");
    }

    [Fact]
    public void GetResourceMetricsScript_ShouldReturnValidJavaScript()
    {
        var script = PerformanceAnalyzer.GetResourceMetricsScript;

        script.Should().NotBeNullOrEmpty();
        script.Should().Contain("getEntriesByType");
        script.Should().Contain("resource");
    }
}
```

### 2.2 Implementation

**Create:** `src/CookieScanner/Services/PerformanceAnalyzer.cs`
```csharp
using CookieScanner.Models;

namespace CookieScanner.Services;

public static class PerformanceAnalyzer
{
    public static string GetWebVitalsScript => @"
        (async () => {
            const vitals = {
                lcp: null,
                cls: 0,
                fcp: null,
                ttfb: null,
                tbt: 0,
                inp: null,
                domContentLoaded: null,
                pageLoadTime: null
            };

            // Navigation Timing
            const navEntry = performance.getEntriesByType('navigation')[0];
            if (navEntry) {
                vitals.ttfb = navEntry.responseStart - navEntry.fetchStart;
                vitals.domContentLoaded = navEntry.domContentLoadedEventEnd;
                vitals.pageLoadTime = navEntry.loadEventEnd;
            }

            // First Contentful Paint
            const fcpEntry = performance.getEntriesByName('first-contentful-paint')[0];
            if (fcpEntry) vitals.fcp = fcpEntry.startTime;

            return new Promise(resolve => {
                // LCP Observer
                try {
                    new PerformanceObserver((list) => {
                        const entries = list.getEntries();
                        if (entries.length > 0) {
                            vitals.lcp = entries[entries.length - 1].renderTime ||
                                        entries[entries.length - 1].loadTime;
                        }
                    }).observe({ type: 'largest-contentful-paint', buffered: true });
                } catch (e) {}

                // CLS Observer
                try {
                    new PerformanceObserver((list) => {
                        for (const entry of list.getEntries()) {
                            if (!entry.hadRecentInput) vitals.cls += entry.value;
                        }
                    }).observe({ type: 'layout-shift', buffered: true });
                } catch (e) {}

                // TBT (Long Tasks)
                try {
                    new PerformanceObserver((list) => {
                        for (const entry of list.getEntries()) {
                            if (entry.duration > 50) {
                                vitals.tbt += entry.duration - 50;
                            }
                        }
                    }).observe({ type: 'longtask', buffered: true });
                } catch (e) {}

                // First Input (for INP approximation)
                try {
                    new PerformanceObserver((list) => {
                        const entry = list.getEntries()[0];
                        if (entry) vitals.inp = entry.processingStart - entry.startTime;
                    }).observe({ type: 'first-input', buffered: true });
                } catch (e) {}

                // Allow metrics to settle
                setTimeout(() => resolve(vitals), 2000);
            });
        })()
    ";

    public static string GetResourceMetricsScript => @"
        (() => {
            const resources = performance.getEntriesByType('resource');
            const metrics = {
                totalRequests: resources.length,
                totalSize: 0,
                jsSize: 0, jsCount: 0,
                cssSize: 0, cssCount: 0,
                imageSize: 0, imageCount: 0,
                fontSize: 0, fontCount: 0,
                otherSize: 0, otherCount: 0,
                thirdPartyRequests: 0,
                thirdPartySize: 0
            };

            const currentHost = window.location.host;

            for (const r of resources) {
                const size = r.transferSize || 0;
                metrics.totalSize += size;

                // Check if third-party
                try {
                    const url = new URL(r.name);
                    if (url.host !== currentHost) {
                        metrics.thirdPartyRequests++;
                        metrics.thirdPartySize += size;
                    }
                } catch (e) {}

                // Categorize by type
                const type = r.initiatorType;
                if (type === 'script' || r.name.endsWith('.js')) {
                    metrics.jsSize += size;
                    metrics.jsCount++;
                } else if (type === 'css' || type === 'link' || r.name.endsWith('.css')) {
                    metrics.cssSize += size;
                    metrics.cssCount++;
                } else if (type === 'img' || /\.(png|jpg|jpeg|gif|webp|svg|ico)$/i.test(r.name)) {
                    metrics.imageSize += size;
                    metrics.imageCount++;
                } else if (/\.(woff2?|ttf|otf|eot)$/i.test(r.name)) {
                    metrics.fontSize += size;
                    metrics.fontCount++;
                } else {
                    metrics.otherSize += size;
                    metrics.otherCount++;
                }
            }

            return metrics;
        })()
    ";

    public static string GetSimulateInteractionScript => @"
        (async () => {
            return new Promise(resolve => {
                let inp = null;

                const observer = new PerformanceObserver((list) => {
                    const entry = list.getEntries()[0];
                    if (entry) inp = entry.duration;
                });

                try {
                    observer.observe({ type: 'event', buffered: false, durationThreshold: 0 });
                } catch (e) {
                    resolve(null);
                    return;
                }

                // Simulate click
                const clickable = document.querySelector('button, a, [onclick]') || document.body;
                clickable.click();

                setTimeout(() => resolve(inp), 500);
            });
        })()
    ";

    public static int CalculateScore(WebVitalMetrics metrics)
    {
        var weights = new (double? value, Func<double, string> getStatus, int weight)[]
        {
            (metrics.LCP, WebVitalMetrics.GetLcpStatus, 25),
            (metrics.CLS, WebVitalMetrics.GetClsStatus, 25),
            (metrics.FCP, WebVitalMetrics.GetFcpStatus, 15),
            (metrics.TTFB, WebVitalMetrics.GetTtfbStatus, 10),
            (metrics.TBT, WebVitalMetrics.GetTbtStatus, 15),
            (metrics.INP, WebVitalMetrics.GetInpStatus, 10)
        };

        var totalWeight = 0;
        var totalScore = 0;

        foreach (var (value, getStatus, weight) in weights)
        {
            if (value.HasValue)
            {
                totalWeight += weight;
                var status = getStatus(value.Value);
                totalScore += status switch
                {
                    "good" => weight,
                    "needs-improvement" => weight / 2,
                    _ => 0
                };
            }
        }

        return totalWeight > 0 ? (int)Math.Round(100.0 * totalScore / totalWeight) : 0;
    }

    public static List<PerformanceIssue> CollectIssues(WebVitalMetrics metrics, ResourceMetrics resources)
    {
        var issues = new List<PerformanceIssue>();

        // LCP issues
        if (metrics.LCP.HasValue)
        {
            var status = WebVitalMetrics.GetLcpStatus(metrics.LCP.Value);
            if (status != "good")
            {
                issues.Add(new PerformanceIssue
                {
                    Severity = status == "poor" ? "error" : "warning",
                    Code = "SLOW_LCP",
                    Message = $"Largest Contentful Paint is {status} ({metrics.LCP:F0}ms)",
                    Metric = "LCP",
                    Value = metrics.LCP,
                    Threshold = 2500
                });
            }
        }

        // CLS issues
        if (metrics.CLS.HasValue && WebVitalMetrics.GetClsStatus(metrics.CLS.Value) != "good")
        {
            var status = WebVitalMetrics.GetClsStatus(metrics.CLS.Value);
            issues.Add(new PerformanceIssue
            {
                Severity = status == "poor" ? "error" : "warning",
                Code = "HIGH_CLS",
                Message = $"Cumulative Layout Shift is {status} ({metrics.CLS:F3})",
                Metric = "CLS",
                Value = metrics.CLS,
                Threshold = 0.1
            });
        }

        // FCP issues
        if (metrics.FCP.HasValue && WebVitalMetrics.GetFcpStatus(metrics.FCP.Value) != "good")
        {
            var status = WebVitalMetrics.GetFcpStatus(metrics.FCP.Value);
            issues.Add(new PerformanceIssue
            {
                Severity = status == "poor" ? "error" : "warning",
                Code = "SLOW_FCP",
                Message = $"First Contentful Paint is {status} ({metrics.FCP:F0}ms)",
                Metric = "FCP",
                Value = metrics.FCP,
                Threshold = 1800
            });
        }

        // TTFB issues
        if (metrics.TTFB.HasValue && WebVitalMetrics.GetTtfbStatus(metrics.TTFB.Value) != "good")
        {
            var status = WebVitalMetrics.GetTtfbStatus(metrics.TTFB.Value);
            issues.Add(new PerformanceIssue
            {
                Severity = status == "poor" ? "error" : "warning",
                Code = "SLOW_TTFB",
                Message = $"Time to First Byte is {status} ({metrics.TTFB:F0}ms)",
                Metric = "TTFB",
                Value = metrics.TTFB,
                Threshold = 800
            });
        }

        // TBT issues
        if (metrics.TBT.HasValue && WebVitalMetrics.GetTbtStatus(metrics.TBT.Value) != "good")
        {
            var status = WebVitalMetrics.GetTbtStatus(metrics.TBT.Value);
            issues.Add(new PerformanceIssue
            {
                Severity = status == "poor" ? "error" : "warning",
                Code = "HIGH_TBT",
                Message = $"Total Blocking Time is {status} ({metrics.TBT:F0}ms)",
                Metric = "TBT",
                Value = metrics.TBT,
                Threshold = 200
            });
        }

        // INP issues
        if (metrics.INP.HasValue && WebVitalMetrics.GetInpStatus(metrics.INP.Value) != "good")
        {
            var status = WebVitalMetrics.GetInpStatus(metrics.INP.Value);
            issues.Add(new PerformanceIssue
            {
                Severity = status == "poor" ? "error" : "warning",
                Code = "SLOW_INP",
                Message = $"Interaction to Next Paint is {status} ({metrics.INP:F0}ms)",
                Metric = "INP",
                Value = metrics.INP,
                Threshold = 200
            });
        }

        // Resource issues
        if (resources.JsSize > 1_000_000)  // > 1MB
        {
            issues.Add(new PerformanceIssue
            {
                Severity = resources.JsSize > 2_000_000 ? "error" : "warning",
                Code = "LARGE_JS",
                Message = $"JavaScript bundle too large ({resources.JsSize / 1024:F0} KB)",
                Value = resources.JsSize,
                Threshold = 1_000_000
            });
        }

        if (resources.TotalRequests > 100)
        {
            issues.Add(new PerformanceIssue
            {
                Severity = resources.TotalRequests > 200 ? "error" : "warning",
                Code = "TOO_MANY_REQUESTS",
                Message = $"Too many HTTP requests ({resources.TotalRequests})",
                Value = resources.TotalRequests,
                Threshold = 100
            });
        }

        if (resources.ThirdPartySize > 500_000)  // > 500KB
        {
            issues.Add(new PerformanceIssue
            {
                Severity = "warning",
                Code = "HEAVY_THIRD_PARTY",
                Message = $"Third-party resources are heavy ({resources.ThirdPartySize / 1024:F0} KB)",
                Value = resources.ThirdPartySize,
                Threshold = 500_000
            });
        }

        return issues;
    }
}
```

### 2.3 Verification
```
Use test-agent to run tests for PerformanceAnalyzerTests
→ Expected: ✅ ALL PASS (10 tests passed)
```

---

## TDDAB-3: Performance Collector Service

### 3.1 Tests First

**Create:** `src/CookieScannerCli.Tests/Services/PerformanceCollectorTests.cs`
```csharp
using CookieScanner.Models;
using CookieScanner.Services;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Services;

public class PerformanceCollectorTests
{
    [Fact]
    public void AggregateResults_ShouldCalculateAverageScore()
    {
        var pages = new List<PerformancePageResult>
        {
            new() { Url = "https://example.com/1", Score = 80 },
            new() { Url = "https://example.com/2", Score = 60 },
            new() { Url = "https://example.com/3", Score = 100 }
        };

        var summary = PerformanceCollector.AggregateResults(pages);

        summary.AverageScore.Should().Be(80);
        summary.PagesAnalyzed.Should().Be(3);
    }

    [Fact]
    public void AggregateResults_ShouldCalculateMetricAverages()
    {
        var pages = new List<PerformancePageResult>
        {
            new()
            {
                Url = "https://example.com/1",
                Score = 80,
                Metrics = new WebVitalMetrics { LCP = 2000, CLS = 0.05, FCP = 1000 }
            },
            new()
            {
                Url = "https://example.com/2",
                Score = 60,
                Metrics = new WebVitalMetrics { LCP = 3000, CLS = 0.15, FCP = 2000 }
            }
        };

        var summary = PerformanceCollector.AggregateResults(pages);

        summary.CoreWebVitals.LCP.Average.Should().Be(2500);
        summary.CoreWebVitals.CLS.Average.Should().Be(0.1);
        summary.CoreWebVitals.FCP.Average.Should().Be(1500);
    }

    [Fact]
    public void AggregateResults_ShouldSetStatusFromAverage()
    {
        var pages = new List<PerformancePageResult>
        {
            new()
            {
                Url = "https://example.com/1",
                Score = 90,
                Metrics = new WebVitalMetrics { LCP = 2000 }  // good
            },
            new()
            {
                Url = "https://example.com/2",
                Score = 90,
                Metrics = new WebVitalMetrics { LCP = 2400 }  // good
            }
        };

        var summary = PerformanceCollector.AggregateResults(pages);

        summary.CoreWebVitals.LCP.Status.Should().Be("good");  // avg 2200 < 2500
    }

    [Fact]
    public void AggregateResults_WithEmptyList_ShouldReturnEmptySummary()
    {
        var pages = new List<PerformancePageResult>();

        var summary = PerformanceCollector.AggregateResults(pages);

        summary.AverageScore.Should().Be(0);
        summary.PagesAnalyzed.Should().Be(0);
    }
}
```

### 3.2 Implementation

**Create:** `src/CookieScanner/Services/PerformanceCollector.cs`
```csharp
using CookieScanner.Models;
using Microsoft.Playwright;

namespace CookieScanner.Services;

public class PerformanceCollector
{
    public static async Task<PerformancePageResult> CollectAsync(IPage page, string url, string host)
    {
        var result = new PerformancePageResult { Url = url };

        try
        {
            // Collect Web Vitals
            var vitals = await page.EvaluateAsync<WebVitalMetrics>(PerformanceAnalyzer.GetWebVitalsScript);
            result.Metrics = vitals ?? new WebVitalMetrics();

            // Collect Resource Metrics
            var resources = await page.EvaluateAsync<ResourceMetrics>(PerformanceAnalyzer.GetResourceMetricsScript);
            result.Resources = resources ?? new ResourceMetrics();

            // Try to get INP via simulated interaction
            try
            {
                var inp = await page.EvaluateAsync<double?>(PerformanceAnalyzer.GetSimulateInteractionScript);
                if (inp.HasValue && inp > 0)
                {
                    result.Metrics.INP = inp;
                }
            }
            catch
            {
                // INP simulation failed, continue without it
            }

            // Calculate score and collect issues
            result.Score = PerformanceAnalyzer.CalculateScore(result.Metrics);
            result.Issues = PerformanceAnalyzer.CollectIssues(result.Metrics, result.Resources);
        }
        catch (Exception ex)
        {
            result.Issues.Add(new PerformanceIssue
            {
                Severity = "error",
                Code = "COLLECTION_ERROR",
                Message = ex.Message
            });
        }

        return result;
    }

    public static PerformanceSummary AggregateResults(List<PerformancePageResult> pages)
    {
        if (pages.Count == 0)
            return new PerformanceSummary();

        var summary = new PerformanceSummary
        {
            AverageScore = (int)pages.Average(p => p.Score),
            PagesAnalyzed = pages.Count
        };

        // Aggregate each metric
        var lcpValues = pages.Where(p => p.Metrics.LCP.HasValue).Select(p => p.Metrics.LCP!.Value).ToList();
        var clsValues = pages.Where(p => p.Metrics.CLS.HasValue).Select(p => p.Metrics.CLS!.Value).ToList();
        var fcpValues = pages.Where(p => p.Metrics.FCP.HasValue).Select(p => p.Metrics.FCP!.Value).ToList();
        var ttfbValues = pages.Where(p => p.Metrics.TTFB.HasValue).Select(p => p.Metrics.TTFB!.Value).ToList();
        var tbtValues = pages.Where(p => p.Metrics.TBT.HasValue).Select(p => p.Metrics.TBT!.Value).ToList();
        var inpValues = pages.Where(p => p.Metrics.INP.HasValue).Select(p => p.Metrics.INP!.Value).ToList();

        summary.CoreWebVitals.LCP = AggregateMetric(lcpValues, WebVitalMetrics.GetLcpStatus);
        summary.CoreWebVitals.CLS = AggregateMetric(clsValues, WebVitalMetrics.GetClsStatus);
        summary.CoreWebVitals.FCP = AggregateMetric(fcpValues, WebVitalMetrics.GetFcpStatus);
        summary.CoreWebVitals.TTFB = AggregateMetric(ttfbValues, WebVitalMetrics.GetTtfbStatus);
        summary.CoreWebVitals.TBT = AggregateMetric(tbtValues, WebVitalMetrics.GetTbtStatus);
        summary.CoreWebVitals.INP = AggregateMetric(inpValues, WebVitalMetrics.GetInpStatus);

        return summary;
    }

    private static MetricSummary AggregateMetric(List<double> values, Func<double, string> getStatus)
    {
        if (values.Count == 0)
            return new MetricSummary { Status = "no-data" };

        var avg = values.Average();
        return new MetricSummary
        {
            Average = Math.Round(avg, 2),
            Min = Math.Round(values.Min(), 2),
            Max = Math.Round(values.Max(), 2),
            Status = getStatus(avg)
        };
    }
}
```

### 3.3 Verification
```
Use test-agent to run tests for PerformanceCollectorTests
→ Expected: ✅ ALL PASS (4 tests passed)
```

---

## TDDAB-4: Integration into SeoCrawlerService

### 4.1 Update ScanResult Model

**Edit:** `src/CookieScanner/Models/ScanResult.cs`
Add after `Seo` property:
```csharp
[JsonPropertyName("performance")]
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public PerformanceResult? Performance { get; set; }
```

### 4.2 Update SeoCrawlerService

**Edit:** `src/CookieScanner/Services/SeoCrawlerService.cs`

Change `WaitUntil` from `DOMContentLoaded` to `NetworkIdle`:
```csharp
await page.GotoAsync(url, new PageGotoOptions
{
    WaitUntil = WaitUntilState.NetworkIdle,  // Changed for performance metrics
    Timeout = 30000  // Increased timeout
});
```

Add after `await page.WaitForTimeoutAsync(500);`:
```csharp
// Wait for performance metrics to settle
await page.WaitForTimeoutAsync(2000);
```

Add performance collection in the crawl loop after SEO analysis:
```csharp
var seoResult = SeoPageAnalyzer.AnalyzePage(html, url, host);
pages.Add(seoResult);

// Collect performance metrics
var perfResult = await PerformanceCollector.CollectAsync(page, url, host);
performancePages.Add(perfResult);
```

Add aggregation before return:
```csharp
var performanceSummary = PerformanceCollector.AggregateResults(performancePages);
```

### 4.3 Verification
```
Use build-agent to build CookieScannerCli.sln
→ Expected: ✅ CLEAN (0 errors, 0 warnings)

Use test-agent to run all tests
→ Expected: ✅ ALL PASS
```

---

## TDDAB-5: Update manifest.json

**Edit:** `manifest.json`

Update version:
```json
"version": "1.2.0"
```

Add to output.properties:
```json
"performance": {
  "type": "object",
  "description": "Performance analysis results",
  "properties": {
    "summary": {
      "type": "object",
      "properties": {
        "averageScore": { "type": "integer" },
        "pagesAnalyzed": { "type": "integer" },
        "coreWebVitals": { "type": "object" }
      }
    },
    "pages": {
      "type": "array",
      "items": {
        "type": "object",
        "properties": {
          "url": { "type": "string" },
          "score": { "type": "integer" },
          "metrics": { "type": "object" },
          "resources": { "type": "object" },
          "issues": { "type": "array" }
        }
      }
    }
  }
}
```

---

## TDDAB-6: Docker & Final Test

### 6.1 Rebuild Docker
```bash
docker build -t cookie-scanner:1.2.0 .
```

### 6.2 End-to-End Test
```bash
echo '{"url":"https://example.com","maxPages":3}' | docker run -i cookie-scanner:1.2.0
```

Expected output contains:
```json
{
  "seo": { ... },
  "performance": {
    "summary": {
      "averageScore": 75,
      "coreWebVitals": {
        "lcp": { "average": 2100, "status": "good" },
        "cls": { "average": 0.05, "status": "good" }
      }
    },
    "pages": [...]
  }
}
```

---

## Execution Order

1. **TDDAB-1**: Performance Models (foundation)
2. **TDDAB-2**: PerformanceAnalyzer (JS scripts, score calculation)
3. **TDDAB-3**: PerformanceCollector (aggregation)
4. **TDDAB-4**: Integration into SeoCrawlerService
5. **TDDAB-5**: Update manifest.json
6. **TDDAB-6**: Docker rebuild + E2E test

## Estimated Tests
- TDDAB-1: ~9 tests
- TDDAB-2: ~10 tests
- TDDAB-3: ~4 tests
- **Total: ~23 tests**

## Final Validation
```
Use build-agent to build CookieScannerCli.sln
→ Expected: ✅ CLEAN (0 errors, 0 warnings)

Use test-agent to run all tests
→ Expected: ✅ ALL PASS (68 existing + 23 new = 91 tests)

Docker E2E (manual):
docker build -t cookie-scanner:1.2.0 .
echo '{"url":"https://example.com","maxPages":3}' | docker run -i cookie-scanner:1.2.0 | jq '.performance.summary'
→ Expected: Summary object with averageScore, coreWebVitals
```
