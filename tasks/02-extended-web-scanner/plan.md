# TDDAB Plan: SEO Scanner with Crawling

**Feature:** 02-extended-web-scanner
**Status:** ✅ COMPLETE

## Overview
Rozšíriť existujúci cookie-scanner o SEO analýzu s crawlovaním celého webu.

**Input:**
```json
{
  "url": "https://example.com",
  "maxPages": 100
}
```

**Output:**
- Cookies (existujúce - len pre hlavnú URL)
- SEO summary (agregované za celý web)
- SEO per-page detail (každá stránka zvlášť)

---

## TDDAB-1: SeoResult Models

### 1.1 Tests First

**Create:** `src/CookieScannerCli.Tests/Models/SeoModelsTests.cs`
```csharp
using CookieScanner.Models;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Models;

public class SeoModelsTests
{
    [Fact]
    public void SeoPageResult_ShouldHaveUrlAndScore()
    {
        var page = new SeoPageResult
        {
            Url = "https://example.com/page",
            Score = 85
        };

        page.Url.Should().Be("https://example.com/page");
        page.Score.Should().Be(85);
    }

    [Fact]
    public void SeoSummary_ShouldAggregateScores()
    {
        var summary = new SeoSummary
        {
            AverageScore = 75,
            PagesScanned = 42,
            PagesWithErrors = 5
        };

        summary.AverageScore.Should().Be(75);
        summary.PagesScanned.Should().Be(42);
    }

    [Fact]
    public void SeoIssue_ShouldStoreSeverityCodeMessage()
    {
        var issue = new SeoIssue
        {
            Severity = "error",
            Code = "MISSING_TITLE",
            Message = "Page is missing title tag"
        };

        issue.Severity.Should().Be("error");
        issue.Code.Should().Be("MISSING_TITLE");
    }

    [Theory]
    [InlineData(0, "error")]
    [InlineData(49, "warning")]
    [InlineData(50, "ok")]
    [InlineData(60, "ok")]
    [InlineData(61, "warning")]
    public void TitleInfo_Status_ShouldReflectLength(int length, string expectedStatus)
    {
        var info = new TitleInfo { Value = new string('a', length), Length = length };
        info.UpdateStatus();

        info.Status.Should().Be(expectedStatus);
    }
}
```

### 1.2 Implementation

**Create:** `src/CookieScanner/Models/SeoModels.cs`
```csharp
using System.Text.Json.Serialization;

namespace CookieScanner.Models;

/// <summary>
/// Complete SEO result for entire website
/// </summary>
public class SeoResult
{
    [JsonPropertyName("summary")]
    public SeoSummary Summary { get; set; } = new();

    [JsonPropertyName("pages")]
    public List<SeoPageResult> Pages { get; set; } = [];
}

/// <summary>
/// Aggregated SEO summary for entire website
/// </summary>
public class SeoSummary
{
    [JsonPropertyName("averageScore")]
    public int AverageScore { get; set; }

    [JsonPropertyName("pagesScanned")]
    public int PagesScanned { get; set; }

    [JsonPropertyName("pagesWithErrors")]
    public int PagesWithErrors { get; set; }

    [JsonPropertyName("pagesWithWarnings")]
    public int PagesWithWarnings { get; set; }

    [JsonPropertyName("topIssues")]
    public List<SeoIssueCount> TopIssues { get; set; } = [];

    [JsonPropertyName("robotsTxt")]
    public RobotsTxtInfo RobotsTxt { get; set; } = new();

    [JsonPropertyName("sitemap")]
    public SitemapInfo Sitemap { get; set; } = new();
}

/// <summary>
/// Issue with count (for aggregated top issues)
/// </summary>
public class SeoIssueCount
{
    [JsonPropertyName("code")]
    public required string Code { get; set; }

    [JsonPropertyName("severity")]
    public required string Severity { get; set; }

    [JsonPropertyName("message")]
    public required string Message { get; set; }

    [JsonPropertyName("count")]
    public int Count { get; set; }

    [JsonPropertyName("affectedUrls")]
    public List<string> AffectedUrls { get; set; } = [];
}

/// <summary>
/// SEO result for single page
/// </summary>
public class SeoPageResult
{
    [JsonPropertyName("url")]
    public required string Url { get; set; }

    [JsonPropertyName("score")]
    public int Score { get; set; }

    [JsonPropertyName("title")]
    public TitleInfo Title { get; set; } = new();

    [JsonPropertyName("description")]
    public DescriptionInfo Description { get; set; } = new();

    [JsonPropertyName("h1")]
    public H1Info H1 { get; set; } = new();

    [JsonPropertyName("canonical")]
    public CanonicalInfo Canonical { get; set; } = new();

    [JsonPropertyName("robots")]
    public RobotsInfo Robots { get; set; } = new();

    [JsonPropertyName("viewport")]
    public ViewportInfo Viewport { get; set; } = new();

    [JsonPropertyName("lang")]
    public LangInfo Lang { get; set; } = new();

    [JsonPropertyName("images")]
    public ImagesInfo Images { get; set; } = new();

    [JsonPropertyName("links")]
    public LinksInfo Links { get; set; } = new();

    [JsonPropertyName("structuredData")]
    public StructuredDataInfo StructuredData { get; set; } = new();

    [JsonPropertyName("issues")]
    public List<SeoIssue> Issues { get; set; } = [];
}

// Sub-models for page analysis
public class TitleInfo
{
    [JsonPropertyName("value")]
    public string? Value { get; set; }

    [JsonPropertyName("length")]
    public int Length { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "unknown";

    public void UpdateStatus()
    {
        if (string.IsNullOrEmpty(Value))
            Status = "error";
        else if (Length >= 50 && Length <= 60)
            Status = "ok";
        else
            Status = "warning";
    }
}

public class DescriptionInfo
{
    [JsonPropertyName("value")]
    public string? Value { get; set; }

    [JsonPropertyName("length")]
    public int Length { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "unknown";

    public void UpdateStatus()
    {
        if (string.IsNullOrEmpty(Value))
            Status = "error";
        else if (Length >= 120 && Length <= 160)
            Status = "ok";
        else
            Status = "warning";
    }
}

public class H1Info
{
    [JsonPropertyName("count")]
    public int Count { get; set; }

    [JsonPropertyName("values")]
    public List<string> Values { get; set; } = [];

    [JsonPropertyName("status")]
    public string Status { get; set; } = "unknown";

    public void UpdateStatus()
    {
        Status = Count switch
        {
            0 => "error",
            1 => "ok",
            _ => "warning"
        };
    }
}

public class CanonicalInfo
{
    [JsonPropertyName("value")]
    public string? Value { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "missing";
}

public class RobotsInfo
{
    [JsonPropertyName("index")]
    public bool Index { get; set; } = true;

    [JsonPropertyName("follow")]
    public bool Follow { get; set; } = true;

    [JsonPropertyName("content")]
    public string? Content { get; set; }
}

public class ViewportInfo
{
    [JsonPropertyName("present")]
    public bool Present { get; set; }

    [JsonPropertyName("content")]
    public string? Content { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "missing";
}

public class LangInfo
{
    [JsonPropertyName("value")]
    public string? Value { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "missing";
}

public class ImagesInfo
{
    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("withAlt")]
    public int WithAlt { get; set; }

    [JsonPropertyName("withoutAlt")]
    public int WithoutAlt { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "ok";
}

public class LinksInfo
{
    [JsonPropertyName("internal")]
    public int Internal { get; set; }

    [JsonPropertyName("external")]
    public int External { get; set; }

    [JsonPropertyName("total")]
    public int Total { get; set; }
}

public class StructuredDataInfo
{
    [JsonPropertyName("present")]
    public bool Present { get; set; }

    [JsonPropertyName("types")]
    public List<string> Types { get; set; } = [];
}

public class RobotsTxtInfo
{
    [JsonPropertyName("exists")]
    public bool Exists { get; set; }

    [JsonPropertyName("allowsCrawling")]
    public bool AllowsCrawling { get; set; } = true;

    [JsonPropertyName("status")]
    public string Status { get; set; } = "unknown";
}

public class SitemapInfo
{
    [JsonPropertyName("exists")]
    public bool Exists { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("urlCount")]
    public int UrlCount { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = "unknown";
}

public class SeoIssue
{
    [JsonPropertyName("severity")]
    public required string Severity { get; set; }

    [JsonPropertyName("code")]
    public required string Code { get; set; }

    [JsonPropertyName("message")]
    public required string Message { get; set; }
}
```

### 1.3 Verification
```
Use build-agent to build CookieScannerCli.sln
→ Expected: ✅ CLEAN (0 errors, 0 warnings)

Use test-agent to run tests for SeoModelsTests
→ Expected: ✅ ALL PASS (5 tests passed)
```

---

## TDDAB-2: Update ScanRequest Model

### 2.1 Tests First

**Create:** `src/CookieScannerCli.Tests/Models/ScanRequestTests.cs`
```csharp
using CookieScanner.Models;
using FluentAssertions;
using System.Text.Json;
using Xunit;

namespace CookieScannerCli.Tests.Models;

public class ScanRequestTests
{
    [Fact]
    public void ScanRequest_ShouldDeserializeMaxPages()
    {
        var json = """{"url": "https://example.com", "maxPages": 50}""";
        var request = JsonSerializer.Deserialize<ScanRequest>(json);

        request!.MaxPages.Should().Be(50);
    }

    [Fact]
    public void ScanRequest_MaxPages_ShouldDefaultTo100()
    {
        var json = """{"url": "https://example.com"}""";
        var request = JsonSerializer.Deserialize<ScanRequest>(json);

        request!.MaxPages.Should().Be(100);
    }

    [Fact]
    public void ScanRequest_MaxPages_ShouldClampToRange()
    {
        var request = new ScanRequest { Url = "https://example.com", MaxPages = 1000 };
        request.GetEffectiveMaxPages().Should().Be(500); // max 500

        request.MaxPages = 0;
        request.GetEffectiveMaxPages().Should().Be(1); // min 1
    }
}
```

### 2.2 Implementation

**Edit:** `src/CookieScanner/Models/ScanRequest.cs`
```csharp
using System.Text.Json.Serialization;

namespace CookieScanner.Models;

public class ScanRequest
{
    [JsonPropertyName("url")]
    public required string Url { get; set; }

    [JsonPropertyName("maxPages")]
    public int MaxPages { get; set; } = 100;

    public int GetEffectiveMaxPages() => Math.Clamp(MaxPages, 1, 500);
}
```

### 2.3 Verification
```
Use test-agent to run tests for ScanRequestTests
→ Expected: ✅ ALL PASS (3 tests passed)
```

---

## TDDAB-3: SeoPageAnalyzer (Single Page Analysis)

### 3.1 Tests First

**Create:** `src/CookieScannerCli.Tests/Services/SeoPageAnalyzerTests.cs`
```csharp
using CookieScanner.Services;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Services;

public class SeoPageAnalyzerTests
{
    [Fact]
    public void ExtractTitle_WithValidTitle_ShouldReturnTitleInfo()
    {
        var html = "<html><head><title>Test Page Title</title></head></html>";
        var result = SeoPageAnalyzer.ExtractTitle(html);

        result.Value.Should().Be("Test Page Title");
        result.Length.Should().Be(15);
    }

    [Fact]
    public void ExtractTitle_WithMissingTitle_ShouldReturnErrorStatus()
    {
        var html = "<html><head></head></html>";
        var result = SeoPageAnalyzer.ExtractTitle(html);

        result.Value.Should().BeNull();
        result.Status.Should().Be("error");
    }

    [Fact]
    public void ExtractDescription_WithValidMeta_ShouldReturnDescriptionInfo()
    {
        var html = """<html><head><meta name="description" content="This is a test description."></head></html>""";
        var result = SeoPageAnalyzer.ExtractDescription(html);

        result.Value.Should().Be("This is a test description.");
    }

    [Fact]
    public void ExtractH1_WithSingleH1_ShouldReturnOkStatus()
    {
        var html = "<html><body><h1>Main Heading</h1></body></html>";
        var result = SeoPageAnalyzer.ExtractH1(html);

        result.Count.Should().Be(1);
        result.Status.Should().Be("ok");
    }

    [Fact]
    public void ExtractH1_WithMultipleH1_ShouldReturnWarningStatus()
    {
        var html = "<html><body><h1>First</h1><h1>Second</h1></body></html>";
        var result = SeoPageAnalyzer.ExtractH1(html);

        result.Count.Should().Be(2);
        result.Status.Should().Be("warning");
    }

    [Fact]
    public void ExtractCanonical_WithCanonicalLink_ShouldReturnUrl()
    {
        var html = """<html><head><link rel="canonical" href="https://example.com/page"></head></html>""";
        var result = SeoPageAnalyzer.ExtractCanonical(html);

        result.Value.Should().Be("https://example.com/page");
        result.Status.Should().Be("ok");
    }

    [Fact]
    public void ExtractViewport_WithViewportMeta_ShouldReturnPresent()
    {
        var html = """<html><head><meta name="viewport" content="width=device-width, initial-scale=1"></head></html>""";
        var result = SeoPageAnalyzer.ExtractViewport(html);

        result.Present.Should().BeTrue();
        result.Status.Should().Be("ok");
    }

    [Fact]
    public void ExtractLang_WithLangAttribute_ShouldReturnLanguage()
    {
        var html = """<html lang="sk"><head></head></html>""";
        var result = SeoPageAnalyzer.ExtractLang(html);

        result.Value.Should().Be("sk");
        result.Status.Should().Be("ok");
    }

    [Fact]
    public void ExtractRobotsMeta_WithNoindex_ShouldReturnFalseIndex()
    {
        var html = """<html><head><meta name="robots" content="noindex, follow"></head></html>""";
        var result = SeoPageAnalyzer.ExtractRobotsMeta(html);

        result.Index.Should().BeFalse();
        result.Follow.Should().BeTrue();
    }

    [Fact]
    public void ExtractImages_ShouldCountAltPresence()
    {
        var html = """
            <html><body>
                <img src="a.jpg" alt="Image A">
                <img src="b.jpg">
                <img src="c.jpg" alt="">
            </body></html>
            """;
        var result = SeoPageAnalyzer.ExtractImages(html);

        result.Total.Should().Be(3);
        result.WithAlt.Should().Be(1);
        result.WithoutAlt.Should().Be(2);
    }

    [Fact]
    public void ExtractLinks_ShouldCategorizeInternalExternal()
    {
        var html = """
            <html><body>
                <a href="/page1">Internal</a>
                <a href="https://example.com/page2">Internal absolute</a>
                <a href="https://other.com">External</a>
            </body></html>
            """;
        var result = SeoPageAnalyzer.ExtractLinks(html, "example.com");

        result.Internal.Should().Be(2);
        result.External.Should().Be(1);
    }

    [Fact]
    public void ExtractStructuredData_WithJsonLd_ShouldDetectTypes()
    {
        var html = """
            <html><head>
                <script type="application/ld+json">{"@type": "Organization"}</script>
            </head></html>
            """;
        var result = SeoPageAnalyzer.ExtractStructuredData(html);

        result.Present.Should().BeTrue();
        result.Types.Should().Contain("Organization");
    }

    [Fact]
    public void AnalyzePage_ShouldReturnCompleteSeoPageResult()
    {
        var html = """
            <html lang="en">
            <head>
                <title>Test Page</title>
                <meta name="description" content="Test description">
                <meta name="viewport" content="width=device-width">
                <link rel="canonical" href="https://example.com">
            </head>
            <body>
                <h1>Main Title</h1>
                <img src="test.jpg" alt="Test">
                <a href="/page">Link</a>
            </body>
            </html>
            """;

        var result = SeoPageAnalyzer.AnalyzePage(html, "https://example.com", "example.com");

        result.Url.Should().Be("https://example.com");
        result.Title.Value.Should().Be("Test Page");
        result.H1.Count.Should().Be(1);
        result.Score.Should().BeGreaterThan(0);
    }

    [Fact]
    public void CalculateScore_WithAllGood_ShouldReturn100()
    {
        var page = new SeoPageResult
        {
            Url = "https://example.com",
            Title = new TitleInfo { Status = "ok" },
            Description = new DescriptionInfo { Status = "ok" },
            H1 = new H1Info { Status = "ok" },
            Canonical = new CanonicalInfo { Status = "ok" },
            Viewport = new ViewportInfo { Status = "ok" },
            Lang = new LangInfo { Status = "ok" },
            Images = new ImagesInfo { Status = "ok" },
            StructuredData = new StructuredDataInfo { Present = true }
        };

        var score = SeoPageAnalyzer.CalculateScore(page);
        score.Should().Be(100);
    }
}
```

### 3.2 Implementation

**Create:** `src/CookieScanner/Services/SeoPageAnalyzer.cs`
```csharp
using System.Text.RegularExpressions;
using CookieScanner.Models;

namespace CookieScanner.Services;

public static partial class SeoPageAnalyzer
{
    public static SeoPageResult AnalyzePage(string html, string url, string host)
    {
        var result = new SeoPageResult
        {
            Url = url,
            Title = ExtractTitle(html),
            Description = ExtractDescription(html),
            H1 = ExtractH1(html),
            Canonical = ExtractCanonical(html),
            Viewport = ExtractViewport(html),
            Lang = ExtractLang(html),
            Robots = ExtractRobotsMeta(html),
            Images = ExtractImages(html),
            Links = ExtractLinks(html, host),
            StructuredData = ExtractStructuredData(html)
        };

        CollectIssues(result);
        result.Score = CalculateScore(result);

        return result;
    }

    public static TitleInfo ExtractTitle(string html)
    {
        var match = TitleRegex().Match(html);
        var info = new TitleInfo();

        if (match.Success)
        {
            info.Value = match.Groups[1].Value.Trim();
            info.Length = info.Value.Length;
        }

        info.UpdateStatus();
        return info;
    }

    public static DescriptionInfo ExtractDescription(string html)
    {
        var match = DescriptionRegex().Match(html);
        if (!match.Success) match = DescriptionRegex2().Match(html);

        var info = new DescriptionInfo();

        if (match.Success)
        {
            info.Value = match.Groups[1].Value.Trim();
            info.Length = info.Value.Length;
        }

        info.UpdateStatus();
        return info;
    }

    public static H1Info ExtractH1(string html)
    {
        var matches = H1Regex().Matches(html);
        var info = new H1Info
        {
            Count = matches.Count,
            Values = matches.Select(m => System.Net.WebUtility.HtmlDecode(m.Groups[1].Value.Trim())).ToList()
        };

        info.UpdateStatus();
        return info;
    }

    public static CanonicalInfo ExtractCanonical(string html)
    {
        var match = CanonicalRegex().Match(html);
        if (!match.Success) match = CanonicalRegex2().Match(html);

        return new CanonicalInfo
        {
            Value = match.Success ? match.Groups[1].Value : null,
            Status = match.Success ? "ok" : "missing"
        };
    }

    public static ViewportInfo ExtractViewport(string html)
    {
        var match = ViewportRegex().Match(html);
        if (!match.Success) match = ViewportRegex2().Match(html);

        return new ViewportInfo
        {
            Present = match.Success,
            Content = match.Success ? match.Groups[1].Value : null,
            Status = match.Success ? "ok" : "missing"
        };
    }

    public static LangInfo ExtractLang(string html)
    {
        var match = LangRegex().Match(html);
        return new LangInfo
        {
            Value = match.Success ? match.Groups[1].Value : null,
            Status = match.Success ? "ok" : "missing"
        };
    }

    public static RobotsInfo ExtractRobotsMeta(string html)
    {
        var match = RobotsMetaRegex().Match(html);
        if (!match.Success) match = RobotsMetaRegex2().Match(html);

        var info = new RobotsInfo();

        if (match.Success)
        {
            var content = match.Groups[1].Value.ToLower();
            info.Content = content;
            info.Index = !content.Contains("noindex");
            info.Follow = !content.Contains("nofollow");
        }

        return info;
    }

    public static ImagesInfo ExtractImages(string html)
    {
        var images = ImgRegex().Matches(html);
        var withAlt = 0;
        var withoutAlt = 0;

        foreach (Match img in images)
        {
            var altMatch = AltRegex().Match(img.Value);
            if (altMatch.Success && !string.IsNullOrWhiteSpace(altMatch.Groups[1].Value))
                withAlt++;
            else
                withoutAlt++;
        }

        return new ImagesInfo
        {
            Total = images.Count,
            WithAlt = withAlt,
            WithoutAlt = withoutAlt,
            Status = withoutAlt == 0 ? "ok" : "warning"
        };
    }

    public static LinksInfo ExtractLinks(string html, string host)
    {
        var links = LinkRegex().Matches(html);
        var internalCount = 0;
        var externalCount = 0;

        foreach (Match link in links)
        {
            var href = link.Groups[1].Value;
            if (string.IsNullOrEmpty(href) || href.StartsWith('#') || href.StartsWith("javascript:"))
                continue;

            if (href.StartsWith('/') || href.Contains(host))
                internalCount++;
            else if (href.StartsWith("http"))
                externalCount++;
            else
                internalCount++;
        }

        return new LinksInfo
        {
            Internal = internalCount,
            External = externalCount,
            Total = internalCount + externalCount
        };
    }

    public static StructuredDataInfo ExtractStructuredData(string html)
    {
        var scripts = JsonLdRegex().Matches(html);
        var types = new List<string>();

        foreach (Match script in scripts)
        {
            var typeMatches = TypeRegex().Matches(script.Groups[1].Value);
            foreach (Match typeMatch in typeMatches)
            {
                types.Add(typeMatch.Groups[1].Value);
            }
        }

        return new StructuredDataInfo
        {
            Present = types.Count > 0,
            Types = types.Distinct().ToList()
        };
    }

    public static int CalculateScore(SeoPageResult result)
    {
        var checks = new[]
        {
            (result.Title.Status, 15),
            (result.Description.Status, 15),
            (result.H1.Status, 10),
            (result.Canonical.Status, 10),
            (result.Viewport.Status, 15),
            (result.Lang.Status, 5),
            (result.Images.Status, 10),
            (result.StructuredData.Present ? "ok" : "missing", 10),
            (result.Links.Internal > 0 ? "ok" : "warning", 10)
        };

        var score = 0;
        foreach (var (status, points) in checks)
        {
            score += status switch
            {
                "ok" => points,
                "warning" => points / 2,
                _ => 0
            };
        }

        return score;
    }

    private static void CollectIssues(SeoPageResult result)
    {
        result.Issues.Clear();

        if (result.Title.Status == "error")
            result.Issues.Add(new SeoIssue { Severity = "error", Code = "MISSING_TITLE", Message = "Page is missing a title tag" });
        else if (result.Title.Status == "warning")
            result.Issues.Add(new SeoIssue { Severity = "warning", Code = "TITLE_LENGTH", Message = $"Title length ({result.Title.Length}) is not optimal (50-60 chars)" });

        if (result.Description.Status == "error")
            result.Issues.Add(new SeoIssue { Severity = "error", Code = "MISSING_DESCRIPTION", Message = "Page is missing meta description" });
        else if (result.Description.Status == "warning")
            result.Issues.Add(new SeoIssue { Severity = "warning", Code = "DESCRIPTION_LENGTH", Message = $"Description length ({result.Description.Length}) is not optimal (120-160 chars)" });

        if (result.H1.Status == "error")
            result.Issues.Add(new SeoIssue { Severity = "error", Code = "MISSING_H1", Message = "Page is missing H1 tag" });
        else if (result.H1.Status == "warning")
            result.Issues.Add(new SeoIssue { Severity = "warning", Code = "MULTIPLE_H1", Message = $"Page has {result.H1.Count} H1 tags (should be 1)" });

        if (result.Canonical.Status == "missing")
            result.Issues.Add(new SeoIssue { Severity = "warning", Code = "MISSING_CANONICAL", Message = "Page is missing canonical URL" });

        if (result.Viewport.Status == "missing")
            result.Issues.Add(new SeoIssue { Severity = "error", Code = "MISSING_VIEWPORT", Message = "Page is missing viewport meta tag (not mobile-friendly)" });

        if (result.Lang.Status == "missing")
            result.Issues.Add(new SeoIssue { Severity = "warning", Code = "MISSING_LANG", Message = "HTML element is missing lang attribute" });

        if (result.Images.WithoutAlt > 0)
            result.Issues.Add(new SeoIssue { Severity = "warning", Code = "IMAGES_NO_ALT", Message = $"{result.Images.WithoutAlt} images are missing alt text" });

        if (!result.StructuredData.Present)
            result.Issues.Add(new SeoIssue { Severity = "info", Code = "NO_STRUCTURED_DATA", Message = "No structured data (JSON-LD) found" });
    }

    // Regex patterns (both attribute orders)
    [GeneratedRegex(@"<title[^>]*>([^<]*)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex TitleRegex();

    [GeneratedRegex(@"<meta\s+name=[""']description[""']\s+content=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex DescriptionRegex();

    [GeneratedRegex(@"<meta\s+content=[""']([^""']*)[""']\s+name=[""']description[""']", RegexOptions.IgnoreCase)]
    private static partial Regex DescriptionRegex2();

    [GeneratedRegex(@"<h1[^>]*>(.*?)</h1>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex H1Regex();

    [GeneratedRegex(@"<link\s+rel=[""']canonical[""']\s+href=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex CanonicalRegex();

    [GeneratedRegex(@"<link\s+href=[""']([^""']*)[""']\s+rel=[""']canonical[""']", RegexOptions.IgnoreCase)]
    private static partial Regex CanonicalRegex2();

    [GeneratedRegex(@"<meta\s+name=[""']viewport[""']\s+content=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex ViewportRegex();

    [GeneratedRegex(@"<meta\s+content=[""']([^""']*)[""']\s+name=[""']viewport[""']", RegexOptions.IgnoreCase)]
    private static partial Regex ViewportRegex2();

    [GeneratedRegex(@"<html[^>]*\slang=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex LangRegex();

    [GeneratedRegex(@"<meta\s+name=[""']robots[""']\s+content=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex RobotsMetaRegex();

    [GeneratedRegex(@"<meta\s+content=[""']([^""']*)[""']\s+name=[""']robots[""']", RegexOptions.IgnoreCase)]
    private static partial Regex RobotsMetaRegex2();

    [GeneratedRegex(@"<img\s[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex ImgRegex();

    [GeneratedRegex(@"alt=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex AltRegex();

    [GeneratedRegex(@"<a\s[^>]*href=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex LinkRegex();

    [GeneratedRegex(@"<script\s+type=[""']application/ld\+json[""'][^>]*>(.*?)</script>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex JsonLdRegex();

    [GeneratedRegex(@"""@type""\s*:\s*""([^""]+)""")]
    private static partial Regex TypeRegex();
}
```

### 3.3 Verification
```
Use test-agent to run tests for SeoPageAnalyzerTests
→ Expected: ✅ ALL PASS (15 tests passed)
```

---

## TDDAB-4: WebCrawler Service

### 4.1 Tests First

**Create:** `src/CookieScannerCli.Tests/Services/WebCrawlerTests.cs`
```csharp
using CookieScanner.Services;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Services;

public class WebCrawlerTests
{
    [Fact]
    public void ExtractInternalLinks_ShouldReturnUniqueLinks()
    {
        var html = """
            <html><body>
                <a href="/page1">Page 1</a>
                <a href="/page2">Page 2</a>
                <a href="/page1">Page 1 again</a>
                <a href="https://example.com/page3">Page 3</a>
                <a href="https://other.com/external">External</a>
            </body></html>
            """;

        var links = WebCrawler.ExtractInternalLinks(html, "https://example.com");

        links.Should().HaveCount(3);
        links.Should().Contain("https://example.com/page1");
        links.Should().Contain("https://example.com/page2");
        links.Should().Contain("https://example.com/page3");
        links.Should().NotContain("https://other.com/external");
    }

    [Fact]
    public void NormalizeUrl_ShouldRemoveFragmentAndTrailingSlash()
    {
        WebCrawler.NormalizeUrl("https://example.com/page#section")
            .Should().Be("https://example.com/page");

        WebCrawler.NormalizeUrl("https://example.com/page/")
            .Should().Be("https://example.com/page");
    }

    [Fact]
    public void IsValidCrawlUrl_ShouldRejectNonHtmlResources()
    {
        WebCrawler.IsValidCrawlUrl("https://example.com/image.jpg").Should().BeFalse();
        WebCrawler.IsValidCrawlUrl("https://example.com/doc.pdf").Should().BeFalse();
        WebCrawler.IsValidCrawlUrl("https://example.com/page").Should().BeTrue();
        WebCrawler.IsValidCrawlUrl("https://example.com/page.html").Should().BeTrue();
    }

    [Fact]
    public async Task ParseSitemap_ShouldExtractUrls()
    {
        var sitemapXml = """
            <?xml version="1.0" encoding="UTF-8"?>
            <urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">
                <url><loc>https://example.com/page1</loc></url>
                <url><loc>https://example.com/page2</loc></url>
            </urlset>
            """;

        var urls = WebCrawler.ParseSitemapXml(sitemapXml);

        urls.Should().HaveCount(2);
        urls.Should().Contain("https://example.com/page1");
    }
}
```

### 4.2 Implementation

**Create:** `src/CookieScanner/Services/WebCrawler.cs`
```csharp
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace CookieScanner.Services;

public static partial class WebCrawler
{
    private static readonly HashSet<string> NonHtmlExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp", ".svg", ".ico",
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
        ".zip", ".rar", ".tar", ".gz",
        ".mp3", ".mp4", ".avi", ".mov", ".webm",
        ".css", ".js", ".json", ".xml", ".rss", ".atom"
    };

    public static List<string> ExtractInternalLinks(string html, string baseUrl)
    {
        var uri = new Uri(baseUrl);
        var host = uri.Host;
        var baseScheme = uri.Scheme;
        var links = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var matches = LinkRegex().Matches(html);

        foreach (Match match in matches)
        {
            var href = match.Groups[1].Value.Trim();

            if (string.IsNullOrEmpty(href) ||
                href.StartsWith('#') ||
                href.StartsWith("javascript:") ||
                href.StartsWith("mailto:") ||
                href.StartsWith("tel:"))
                continue;

            string absoluteUrl;

            if (href.StartsWith("//"))
            {
                absoluteUrl = $"{baseScheme}:{href}";
            }
            else if (href.StartsWith('/'))
            {
                absoluteUrl = $"{baseScheme}://{host}{href}";
            }
            else if (Uri.TryCreate(href, UriKind.Absolute, out var absolute))
            {
                if (!absolute.Host.Equals(host, StringComparison.OrdinalIgnoreCase))
                    continue; // External link
                absoluteUrl = href;
            }
            else
            {
                // Relative link
                absoluteUrl = new Uri(new Uri(baseUrl), href).ToString();
            }

            var normalized = NormalizeUrl(absoluteUrl);
            if (IsValidCrawlUrl(normalized))
            {
                links.Add(normalized);
            }
        }

        return links.ToList();
    }

    public static string NormalizeUrl(string url)
    {
        // Remove fragment
        var fragmentIndex = url.IndexOf('#');
        if (fragmentIndex > 0)
            url = url[..fragmentIndex];

        // Remove trailing slash (except for root)
        if (url.EndsWith('/') && url.Count(c => c == '/') > 3)
            url = url.TrimEnd('/');

        return url;
    }

    public static bool IsValidCrawlUrl(string url)
    {
        var path = new Uri(url).AbsolutePath;
        var extension = Path.GetExtension(path);

        if (!string.IsNullOrEmpty(extension) && NonHtmlExtensions.Contains(extension))
            return false;

        return true;
    }

    public static List<string> ParseSitemapXml(string xml)
    {
        var urls = new List<string>();

        try
        {
            var doc = XDocument.Parse(xml);
            XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

            // Regular sitemap
            foreach (var loc in doc.Descendants(ns + "loc"))
            {
                var url = loc.Value.Trim();
                if (!string.IsNullOrEmpty(url))
                    urls.Add(NormalizeUrl(url));
            }

            // Also check without namespace (some sitemaps don't use it)
            if (urls.Count == 0)
            {
                foreach (var loc in doc.Descendants("loc"))
                {
                    var url = loc.Value.Trim();
                    if (!string.IsNullOrEmpty(url))
                        urls.Add(NormalizeUrl(url));
                }
            }
        }
        catch
        {
            // Invalid XML, return empty list
        }

        return urls;
    }

    public static async Task<List<string>> FetchSitemapUrlsAsync(HttpClient httpClient, string baseUrl)
    {
        var uri = new Uri(baseUrl);
        var sitemapUrls = new[]
        {
            $"{uri.Scheme}://{uri.Host}/sitemap.xml",
            $"{uri.Scheme}://{uri.Host}/sitemap_index.xml"
        };

        foreach (var sitemapUrl in sitemapUrls)
        {
            try
            {
                var response = await httpClient.GetAsync(sitemapUrl);
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var urls = ParseSitemapXml(content);
                    if (urls.Count > 0)
                        return urls;
                }
            }
            catch
            {
                // Continue to next sitemap URL
            }
        }

        return [];
    }

    [GeneratedRegex(@"<a\s[^>]*href=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex LinkRegex();
}
```

### 4.3 Verification
```
Use test-agent to run tests for WebCrawlerTests
→ Expected: ✅ ALL PASS (4 tests passed)
```

---

## TDDAB-5: SeoCrawlerService (Full Crawl Orchestration)

### 5.1 Tests First

**Create:** `src/CookieScannerCli.Tests/Services/SeoCrawlerServiceTests.cs`
```csharp
using CookieScanner.Services;
using CookieScanner.Models;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Services;

public class SeoCrawlerServiceTests
{
    [Fact]
    public void AggregateResults_ShouldCalculateAverageScore()
    {
        var pages = new List<SeoPageResult>
        {
            new() { Url = "https://example.com/1", Score = 80 },
            new() { Url = "https://example.com/2", Score = 60 },
            new() { Url = "https://example.com/3", Score = 100 }
        };

        var summary = SeoCrawlerService.AggregateResults(pages);

        summary.AverageScore.Should().Be(80);
        summary.PagesScanned.Should().Be(3);
    }

    [Fact]
    public void AggregateResults_ShouldCountTopIssues()
    {
        var pages = new List<SeoPageResult>
        {
            new()
            {
                Url = "https://example.com/1",
                Score = 50,
                Issues = [
                    new SeoIssue { Code = "MISSING_TITLE", Severity = "error", Message = "Missing title" },
                    new SeoIssue { Code = "MISSING_H1", Severity = "error", Message = "Missing H1" }
                ]
            },
            new()
            {
                Url = "https://example.com/2",
                Score = 50,
                Issues = [
                    new SeoIssue { Code = "MISSING_TITLE", Severity = "error", Message = "Missing title" }
                ]
            }
        };

        var summary = SeoCrawlerService.AggregateResults(pages);

        summary.TopIssues.Should().HaveCountGreaterThan(0);
        var missingTitle = summary.TopIssues.First(i => i.Code == "MISSING_TITLE");
        missingTitle.Count.Should().Be(2);
        missingTitle.AffectedUrls.Should().HaveCount(2);
    }
}
```

### 5.2 Implementation

**Create:** `src/CookieScanner/Services/SeoCrawlerService.cs`
```csharp
using CookieScanner.Models;
using Microsoft.Playwright;

namespace CookieScanner.Services;

public class SeoCrawlerService
{
    private readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(10) };

    public async Task<SeoResult> CrawlAsync(
        IPage page,
        string baseUrl,
        int maxPages,
        IProgress<(int percent, string message)>? progress = null)
    {
        var uri = new Uri(baseUrl);
        var host = uri.Host;

        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var toVisit = new Queue<string>();
        var pages = new List<SeoPageResult>();

        // Start with base URL
        toVisit.Enqueue(WebCrawler.NormalizeUrl(baseUrl));

        // Try to get URLs from sitemap first
        progress?.Report((5, "Checking sitemap..."));
        var sitemapUrls = await WebCrawler.FetchSitemapUrlsAsync(_httpClient, baseUrl);

        foreach (var url in sitemapUrls.Take(maxPages))
        {
            var normalized = WebCrawler.NormalizeUrl(url);
            if (!visited.Contains(normalized))
                toVisit.Enqueue(normalized);
        }

        progress?.Report((10, $"Found {toVisit.Count} URLs to scan..."));

        // Crawl pages
        var scanned = 0;
        while (toVisit.Count > 0 && scanned < maxPages)
        {
            var url = toVisit.Dequeue();

            if (visited.Contains(url))
                continue;

            visited.Add(url);

            try
            {
                var percentComplete = 10 + (int)((scanned / (float)maxPages) * 80);
                progress?.Report((percentComplete, $"Scanning {scanned + 1}/{maxPages}: {TruncateUrl(url)}"));

                await page.GotoAsync(url, new PageGotoOptions
                {
                    WaitUntil = WaitUntilState.DOMContentLoaded,
                    Timeout = 15000
                });

                await page.WaitForTimeoutAsync(500);

                var html = await page.ContentAsync();
                var pageResult = SeoPageAnalyzer.AnalyzePage(html, url, host);
                pages.Add(pageResult);

                // Extract more links to crawl (only if we need more URLs)
                if (scanned < maxPages - 1)
                {
                    var newLinks = WebCrawler.ExtractInternalLinks(html, url);
                    foreach (var link in newLinks)
                    {
                        if (!visited.Contains(link) && !toVisit.Contains(link))
                            toVisit.Enqueue(link);
                    }
                }

                scanned++;
            }
            catch (Exception ex)
            {
                // Log error but continue crawling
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

        // Check robots.txt and sitemap
        var robotsTxt = await CheckRobotsTxtAsync(baseUrl);
        var sitemap = new SitemapInfo
        {
            Exists = sitemapUrls.Count > 0,
            UrlCount = sitemapUrls.Count,
            Url = sitemapUrls.Count > 0 ? $"{uri.Scheme}://{uri.Host}/sitemap.xml" : null,
            Status = sitemapUrls.Count > 0 ? "ok" : "missing"
        };

        progress?.Report((95, "Calculating summary..."));

        // Aggregate results
        var summary = AggregateResults(pages);
        summary.RobotsTxt = robotsTxt;
        summary.Sitemap = sitemap;

        return new SeoResult
        {
            Summary = summary,
            Pages = pages
        };
    }

    public static SeoSummary AggregateResults(List<SeoPageResult> pages)
    {
        if (pages.Count == 0)
            return new SeoSummary();

        var summary = new SeoSummary
        {
            AverageScore = (int)pages.Average(p => p.Score),
            PagesScanned = pages.Count,
            PagesWithErrors = pages.Count(p => p.Issues.Any(i => i.Severity == "error")),
            PagesWithWarnings = pages.Count(p => p.Issues.Any(i => i.Severity == "warning"))
        };

        // Aggregate top issues
        var issueGroups = pages
            .SelectMany(p => p.Issues.Select(i => new { Issue = i, PageUrl = p.Url }))
            .GroupBy(x => x.Issue.Code)
            .OrderByDescending(g => g.Count())
            .Take(10);

        foreach (var group in issueGroups)
        {
            var first = group.First().Issue;
            summary.TopIssues.Add(new SeoIssueCount
            {
                Code = first.Code,
                Severity = first.Severity,
                Message = first.Message,
                Count = group.Count(),
                AffectedUrls = group.Select(x => x.PageUrl).Distinct().Take(5).ToList()
            });
        }

        return summary;
    }

    private async Task<RobotsTxtInfo> CheckRobotsTxtAsync(string baseUrl)
    {
        var info = new RobotsTxtInfo();

        try
        {
            var uri = new Uri(baseUrl);
            var robotsUrl = $"{uri.Scheme}://{uri.Host}/robots.txt";

            var response = await _httpClient.GetAsync(robotsUrl);
            info.Exists = response.IsSuccessStatusCode;

            if (info.Exists)
            {
                var content = await response.Content.ReadAsStringAsync();
                info.AllowsCrawling = !content.Contains("Disallow: /\n") &&
                                      !content.Contains("Disallow: /\r");
                info.Status = "ok";
            }
            else
            {
                info.Status = "missing";
            }
        }
        catch
        {
            info.Status = "error";
        }

        return info;
    }

    private static string TruncateUrl(string url)
    {
        const int maxLength = 50;
        if (url.Length <= maxLength) return url;

        var uri = new Uri(url);
        var path = uri.AbsolutePath;
        if (path.Length > 30)
            path = "..." + path[^27..];

        return $"{uri.Host}{path}";
    }
}
```

### 5.3 Verification
```
Use test-agent to run tests for SeoCrawlerServiceTests
→ Expected: ✅ ALL PASS (2 tests passed)
```

---

## TDDAB-6: Integrate into CookieScannerService

### 6.1 Update ScanResult Model

**Edit:** `src/CookieScanner/Models/ScanResult.cs`
Add after `Summary` property:
```csharp
[JsonPropertyName("seo")]
[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
public SeoResult? Seo { get; set; }
```

### 6.2 Update CookieScannerService

**Edit:** `src/CookieScanner/Services/CookieScannerService.cs`
Add new field:
```csharp
private readonly SeoCrawlerService _seoCrawler = new();
```

Add after consent detection (around line 110, after `result.Summary = CalculateSummary(result);`):
```csharp
// SEO Crawl Analysis
progress?.Report((50, "Starting SEO analysis..."));
var maxPages = request.GetEffectiveMaxPages();
result.Seo = await _seoCrawler.CrawlAsync(page, request.Url, maxPages, progress);
```

Update progress percentages to accommodate SEO (cookies: 0-50%, SEO: 50-100%).

### 6.3 Verification
```
Use build-agent to build CookieScannerCli.sln
→ Expected: ✅ CLEAN (0 errors, 0 warnings)

Use test-agent to run all tests
→ Expected: ✅ ALL PASS (all existing + new tests)

Manual browser test (j-test-browser):
echo '{"url":"https://example.com","maxPages":3}' | dotnet run --project src/CookieScannerCli
→ Expected: JSON output with "seo.summary" and "seo.pages"
```

---

## TDDAB-7: Update manifest.json

**Edit:** `manifest.json`

Update input schema:
```json
"input": {
  "type": "object",
  "properties": {
    "url": {
      "type": "string",
      "format": "uri",
      "description": "URL of the website to scan"
    },
    "maxPages": {
      "type": "integer",
      "minimum": 1,
      "maximum": 500,
      "default": 100,
      "description": "Maximum number of pages to crawl for SEO analysis"
    }
  },
  "required": ["url"]
}
```

Add to output.properties:
```json
"seo": {
  "type": "object",
  "description": "SEO analysis results for entire website",
  "properties": {
    "summary": {
      "type": "object",
      "properties": {
        "averageScore": { "type": "integer" },
        "pagesScanned": { "type": "integer" },
        "pagesWithErrors": { "type": "integer" },
        "pagesWithWarnings": { "type": "integer" },
        "topIssues": { "type": "array" },
        "robotsTxt": { "type": "object" },
        "sitemap": { "type": "object" }
      }
    },
    "pages": {
      "type": "array",
      "items": {
        "type": "object",
        "properties": {
          "url": { "type": "string" },
          "score": { "type": "integer" },
          "issues": { "type": "array" }
        }
      }
    }
  }
}
```

---

## TDDAB-8: Docker & Final Test

### 8.1 Rebuild Docker
```bash
docker build -t cookie-scanner:1.1.0 .
```

### 8.2 End-to-End Test
```bash
# Quick test with 5 pages
echo '{"url":"https://narybydonorska.sk","maxPages":5}' | docker run -i cookie-scanner:1.1.0

# Full test with 100 pages (takes longer)
echo '{"url":"https://narybydonorska.sk","maxPages":100}' | docker run -i cookie-scanner:1.1.0
```

Expected output:
```json
{
  "url": "...",
  "cookies": { ... },
  "seo": {
    "summary": {
      "averageScore": 75,
      "pagesScanned": 5,
      "topIssues": [...]
    },
    "pages": [
      { "url": "/", "score": 80, "issues": [...] },
      { "url": "/about", "score": 70, "issues": [...] }
    ]
  }
}
```

---

## Execution Order

1. **TDDAB-1**: SeoResult models (foundation)
2. **TDDAB-2**: Update ScanRequest with maxPages
3. **TDDAB-3**: SeoPageAnalyzer (single page analysis)
4. **TDDAB-4**: WebCrawler (link extraction, sitemap parsing)
5. **TDDAB-5**: SeoCrawlerService (orchestration)
6. **TDDAB-6**: Integration into CookieScannerService
7. **TDDAB-7**: Update manifest.json
8. **TDDAB-8**: Docker rebuild + E2E test

## Estimated Tests
- TDDAB-1: ~5 tests
- TDDAB-2: ~3 tests
- TDDAB-3: ~15 tests
- TDDAB-4: ~4 tests
- TDDAB-5: ~2 tests
- **Total: ~29 tests**

## Final Validation
```
Use build-agent to build CookieScannerCli.sln
→ Expected: ✅ CLEAN (0 errors, 0 warnings)

Use test-agent to run all tests
→ Expected: ✅ ALL PASS (37 existing + 29 new = 66 tests)

Docker E2E (manual):
docker build -t cookie-scanner:1.1.0 .
echo '{"url":"https://narybydonorska.sk","maxPages":10}' | docker run -i cookie-scanner:1.1.0 | jq '.seo.summary'
→ Expected: Summary object with averageScore, pagesScanned, topIssues
```
