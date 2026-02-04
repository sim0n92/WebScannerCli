using CookieScanner.Models;
using Microsoft.Playwright;

namespace CookieScanner.Services;

public class SeoCrawlerService
{
    private readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(10) };

    public async Task<(SeoResult Seo, PerformanceResult Performance)> CrawlAsync(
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
        var performancePages = new List<PerformancePageResult>();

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

                // 1. Navigate with DOMContentLoaded (fast, reliable for SEO)
                await page.GotoAsync(url, new PageGotoOptions
                {
                    WaitUntil = WaitUntilState.DOMContentLoaded,
                    Timeout = 15000
                });

                // 2. SEO analysis immediately (HTML is ready)
                var html = await page.ContentAsync();
                var pageResult = SeoPageAnalyzer.AnalyzePage(html, url, host);
                pages.Add(pageResult);

                // 3. Wait for Load state for performance metrics (with timeout fallback)
                try
                {
                    await page.WaitForLoadStateAsync(LoadState.Load, new() { Timeout = 20000 });
                    await page.WaitForTimeoutAsync(2000);  // buffer for LCP to settle

                    // 4. Collect performance metrics
                    var perfResult = await PerformanceCollector.CollectAsync(page, url, host);
                    performancePages.Add(perfResult);
                }
                catch (TimeoutException)
                {
                    // Load timeout - collect what metrics we can anyway
                    var perfResult = await PerformanceCollector.CollectAsync(page, url, host);
                    perfResult.Issues.Add(new PerformanceIssue
                    {
                        Severity = "warning",
                        Code = "LOAD_TIMEOUT",
                        Message = "Page did not fully load, some metrics may be incomplete"
                    });
                    performancePages.Add(perfResult);
                }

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

        // Aggregate SEO results
        var summary = AggregateResults(pages);
        summary.RobotsTxt = robotsTxt;
        summary.Sitemap = sitemap;

        // Aggregate Performance results
        var performanceSummary = PerformanceCollector.AggregateResults(performancePages);

        return (
            new SeoResult { Summary = summary, Pages = pages },
            new PerformanceResult { Summary = performanceSummary, Pages = performancePages }
        );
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
