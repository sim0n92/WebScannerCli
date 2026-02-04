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
