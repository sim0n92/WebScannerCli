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
    public void ParseSitemap_ShouldExtractUrls()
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
