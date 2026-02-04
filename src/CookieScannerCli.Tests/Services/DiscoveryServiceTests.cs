using CookieScanner.Services;
using FluentAssertions;
using Microsoft.Playwright;
using Xunit;

namespace CookieScannerCli.Tests.Services;

public class DiscoveryServiceTests : IAsyncLifetime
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
    public async Task DiscoverAsync_ShouldReturnBaseUrlAtMinimum()
    {
        var service = new DiscoveryService();

        var urls = await service.DiscoverAsync(_page, "https://example.com", limit: 10);

        urls.Should().Contain("https://example.com");
    }

    [Fact]
    public async Task DiscoverAsync_ShouldRespectLimit()
    {
        var service = new DiscoveryService();

        var urls = await service.DiscoverAsync(_page, "https://example.com", limit: 5);

        urls.Count.Should().BeLessOrEqualTo(5);
    }

    [Fact]
    public async Task DiscoverAsync_ShouldNormalizeUrls()
    {
        var service = new DiscoveryService();

        var urls = await service.DiscoverAsync(_page, "https://example.com/", limit: 10);

        // Should not have duplicates
        urls.Distinct().Count().Should().Be(urls.Count);
    }

    [Fact]
    public async Task DiscoverAsync_ShouldOnlyReturnInternalUrls()
    {
        var service = new DiscoveryService();

        var urls = await service.DiscoverAsync(_page, "https://example.com", limit: 100);

        urls.Should().AllSatisfy(url => url.Should().Contain("example.com"));
    }
}
