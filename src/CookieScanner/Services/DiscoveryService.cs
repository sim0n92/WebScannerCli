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
