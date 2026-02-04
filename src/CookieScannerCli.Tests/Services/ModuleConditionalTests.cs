using CookieScanner.Models;
using CookieScanner.Services;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Services;

/// <summary>
/// Tests for module conditional behavior in CookieScannerService.
/// These tests verify that disabled modules result in null/empty output.
/// Note: Full browser tests are slow, so we test with invalid URL to verify
/// the module flags are checked before heavy operations.
/// </summary>
public class ModuleConditionalTests
{
    [Fact]
    public async Task ScanAsync_WithAllModulesDisabled_ShouldReturnMinimalResult()
    {
        // Arrange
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

        // Act
        var result = await service.ScanAsync(request);

        // Assert - with all modules disabled, only URL and date should be set
        result.Url.Should().Be("https://example.com");
        result.ScanDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(60));
        result.Seo.Should().BeNull();
        result.Performance.Should().BeNull();
        result.Legislative.Should().BeNull();
    }

    [Fact]
    public async Task ScanAsync_WithOnlySeoDisabled_ShouldNotPopulateSeoProperty()
    {
        // Arrange
        await using var service = new CookieScannerService();
        var request = new ScanRequest
        {
            Url = "https://example.com",
            DiscoveryLimit = 5,
            MaxPages = 1,
            Modules = new ScanModules
            {
                Cookies = true,
                Seo = false,
                Performance = true,
                Legislative = false
            }
        };

        // Act
        var result = await service.ScanAsync(request);

        // Assert
        result.Seo.Should().BeNull();
        result.Performance.Should().NotBeNull(); // Performance enabled
    }

    [Fact]
    public async Task ScanAsync_WithOnlyPerformanceDisabled_ShouldNotPopulatePerformanceProperty()
    {
        // Arrange
        await using var service = new CookieScannerService();
        var request = new ScanRequest
        {
            Url = "https://example.com",
            DiscoveryLimit = 5,
            MaxPages = 1,
            Modules = new ScanModules
            {
                Cookies = true,
                Seo = true,
                Performance = false,
                Legislative = false
            }
        };

        // Act
        var result = await service.ScanAsync(request);

        // Assert
        result.Performance.Should().BeNull();
        result.Seo.Should().NotBeNull(); // SEO enabled
    }

    [Fact]
    public async Task ScanAsync_WithLegislativeDisabled_ShouldNotPopulateLegislativeProperty_EvenWithApiKey()
    {
        // Arrange
        await using var service = new CookieScannerService();
        var request = new ScanRequest
        {
            Url = "https://example.com",
            DiscoveryLimit = 5,
            GeminiApiKey = "fake-api-key", // Would normally trigger legislative scan
            Modules = new ScanModules
            {
                Cookies = true,
                Seo = false,
                Performance = false,
                Legislative = false // But module is disabled
            }
        };

        // Act
        var result = await service.ScanAsync(request);

        // Assert - Legislative should be null because module is disabled
        result.Legislative.Should().BeNull();
    }

    [Fact]
    public async Task ScanAsync_WithCookiesDisabled_ShouldHaveEmptyCookieLists()
    {
        // Arrange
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

        // Act
        var result = await service.ScanAsync(request);

        // Assert - Cookie lists should be empty (default)
        result.CookiesBeforeConsent.Should().BeEmpty();
        result.CookiesAfterAccept.Should().BeEmpty();
        result.CookiesAfterReject.Should().BeEmpty();
        result.HasConsentBanner.Should().BeFalse();
        result.ConsentBanner.Should().BeNull();
    }
}
