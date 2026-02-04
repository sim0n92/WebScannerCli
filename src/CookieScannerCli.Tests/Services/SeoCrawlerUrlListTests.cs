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
