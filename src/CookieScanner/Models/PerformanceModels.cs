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
