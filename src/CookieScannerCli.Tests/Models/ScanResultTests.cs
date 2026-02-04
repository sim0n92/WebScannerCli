using CookieScanner.Models;
using FluentAssertions;
using System.Text.Json;
using Xunit;

namespace CookieScannerCli.Tests.Models;

public class ScanResultTests
{
    [Fact]
    public void ScanResult_DiscoveredUrls_ShouldDefaultToNull()
    {
        var result = new ScanResult { Url = "https://example.com" };

        result.DiscoveredUrls.Should().BeNull();
    }

    [Fact]
    public void ScanResult_DiscoveredUrls_ShouldSerializeWhenSet()
    {
        var result = new ScanResult
        {
            Url = "https://example.com",
            DiscoveredUrls = ["https://example.com/page1", "https://example.com/page2"]
        };

        var json = JsonSerializer.Serialize(result);

        json.Should().Contain("discoveredUrls");
        json.Should().Contain("page1");
        json.Should().Contain("page2");
    }

    [Fact]
    public void ScanResult_DiscoveredUrls_ShouldNotSerializeWhenNull()
    {
        var result = new ScanResult { Url = "https://example.com" };

        var json = JsonSerializer.Serialize(result);

        json.Should().NotContain("discoveredUrls");
    }
}
