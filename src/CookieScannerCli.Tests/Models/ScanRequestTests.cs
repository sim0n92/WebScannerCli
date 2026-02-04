using CookieScanner.Models;
using FluentAssertions;
using System.Text.Json;
using Xunit;

namespace CookieScannerCli.Tests.Models;

public class ScanRequestTests
{
    [Fact]
    public void ScanRequest_ShouldDeserializeMaxPages()
    {
        var json = """{"url": "https://example.com", "maxPages": 50}""";
        var request = JsonSerializer.Deserialize<ScanRequest>(json);

        request!.MaxPages.Should().Be(50);
    }

    [Fact]
    public void ScanRequest_MaxPages_ShouldDefaultTo100()
    {
        var json = """{"url": "https://example.com"}""";
        var request = JsonSerializer.Deserialize<ScanRequest>(json);

        request!.MaxPages.Should().Be(100);
    }

    [Fact]
    public void ScanRequest_MaxPages_ShouldClampToRange()
    {
        var request = new ScanRequest { Url = "https://example.com", MaxPages = 1000 };
        request.GetEffectiveMaxPages().Should().Be(500); // max 500

        request.MaxPages = 0;
        request.GetEffectiveMaxPages().Should().Be(1); // min 1
    }

    [Fact]
    public void ScanRequest_Modules_ShouldDefaultToAllEnabled()
    {
        var json = """{"url": "https://example.com"}""";
        var request = JsonSerializer.Deserialize<ScanRequest>(json);

        request!.Modules.Should().NotBeNull();
        request.Modules.Cookies.Should().BeTrue();
        request.Modules.Seo.Should().BeTrue();
        request.Modules.Performance.Should().BeTrue();
        request.Modules.Legislative.Should().BeTrue();
    }

    [Fact]
    public void ScanRequest_Modules_ShouldDeserializePartialModules()
    {
        var json = """{"url": "https://example.com", "modules": {"cookies": true, "seo": false}}""";
        var request = JsonSerializer.Deserialize<ScanRequest>(json);

        request!.Modules.Cookies.Should().BeTrue();
        request.Modules.Seo.Should().BeFalse();
        request.Modules.Performance.Should().BeTrue();  // default
        request.Modules.Legislative.Should().BeTrue();  // default
    }

    [Fact]
    public void ScanRequest_Modules_ShouldDeserializeAllDisabled()
    {
        var json = """{"url": "https://example.com", "modules": {"cookies": false, "seo": false, "performance": false, "legislative": false}}""";
        var request = JsonSerializer.Deserialize<ScanRequest>(json);

        request!.Modules.Cookies.Should().BeFalse();
        request.Modules.Seo.Should().BeFalse();
        request.Modules.Performance.Should().BeFalse();
        request.Modules.Legislative.Should().BeFalse();
    }

    [Fact]
    public void ScanRequest_IsModuleEnabled_ShouldRespectFlags()
    {
        var request = new ScanRequest
        {
            Url = "https://example.com",
            Modules = new ScanModules { Seo = false }
        };

        request.IsModuleEnabled("cookies").Should().BeTrue();
        request.IsModuleEnabled("seo").Should().BeFalse();
        request.IsModuleEnabled("performance").Should().BeTrue();
        request.IsModuleEnabled("legislative").Should().BeTrue();
        request.IsModuleEnabled("unknown").Should().BeFalse();
    }

    [Fact]
    public void ScanRequest_DiscoveryLimit_ShouldDefaultToZero()
    {
        var json = """{"url": "https://example.com"}""";
        var request = JsonSerializer.Deserialize<ScanRequest>(json);

        request!.DiscoveryLimit.Should().Be(0);
    }

    [Fact]
    public void ScanRequest_DiscoveryLimit_ShouldDeserialize()
    {
        var json = """{"url": "https://example.com", "discoveryLimit": 200}""";
        var request = JsonSerializer.Deserialize<ScanRequest>(json);

        request!.DiscoveryLimit.Should().Be(200);
    }

    [Fact]
    public void ScanRequest_IsDiscoveryEnabled_ShouldBeFalseWhenZero()
    {
        var request = new ScanRequest { Url = "https://example.com", DiscoveryLimit = 0 };

        request.IsDiscoveryEnabled.Should().BeFalse();
    }

    [Fact]
    public void ScanRequest_IsDiscoveryEnabled_ShouldBeTrueWhenPositive()
    {
        var request = new ScanRequest { Url = "https://example.com", DiscoveryLimit = 100 };

        request.IsDiscoveryEnabled.Should().BeTrue();
    }
}
