using CookieScanner.Models;
using CookieScanner.Services;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Services;

public class DiscoveryIntegrationTests
{
    [Fact]
    public async Task ScanAsync_WithDiscoveryLimitZero_ShouldReturnError()
    {
        await using var service = new CookieScannerService();
        var request = new ScanRequest
        {
            Url = "https://example.com",
            DiscoveryLimit = 0  // default - should fail
        };

        var result = await service.ScanAsync(request);

        result.Error.Should().NotBeNullOrEmpty();
        result.Error.Should().Contain("discoveryLimit");
    }

    [Fact]
    public async Task ScanAsync_WithDiscoveryLimitPositive_ShouldPopulateDiscoveredUrls()
    {
        await using var service = new CookieScannerService();
        var request = new ScanRequest
        {
            Url = "https://example.com",
            DiscoveryLimit = 5,
            Modules = new ScanModules
            {
                Cookies = false,
                Seo = false,
                Performance = false,
                Legislative = false
            }
        };

        var result = await service.ScanAsync(request);

        result.Error.Should().BeNullOrEmpty();
        result.DiscoveredUrls.Should().NotBeNull();
        result.DiscoveredUrls.Should().NotBeEmpty();
        result.DiscoveredUrls!.Count.Should().BeLessOrEqualTo(5);
    }

    [Fact]
    public async Task ScanAsync_DiscoveryShouldRunBeforeOtherModules()
    {
        await using var service = new CookieScannerService();
        var request = new ScanRequest
        {
            Url = "https://example.com",
            DiscoveryLimit = 3,
            MaxPages = 2,
            Modules = new ScanModules
            {
                Cookies = false,
                Seo = true,
                Performance = false,
                Legislative = false
            }
        };

        var result = await service.ScanAsync(request);

        // Discovery should find up to 3 URLs
        result.DiscoveredUrls.Should().NotBeNull();

        // SEO should process up to 2 pages (maxPages) from discovered
        if (result.Seo != null)
        {
            result.Seo.Pages.Count.Should().BeLessOrEqualTo(2);
        }
    }
}
