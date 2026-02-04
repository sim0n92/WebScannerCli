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
