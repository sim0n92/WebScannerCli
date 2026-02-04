using CookieScanner.Models;
using FluentAssertions;
using System.Text.Json;
using Xunit;

namespace CookieScannerCli.Tests.Models;

public class ScanModulesTests
{
    [Fact]
    public void ScanModules_AllProperties_ShouldDefaultToTrue()
    {
        var modules = new ScanModules();

        modules.Cookies.Should().BeTrue();
        modules.Seo.Should().BeTrue();
        modules.Performance.Should().BeTrue();
        modules.Legislative.Should().BeTrue();
    }

    [Fact]
    public void ScanModules_ShouldDeserialize_WithAllPropertiesSpecified()
    {
        var json = """{"cookies": false, "seo": true, "performance": false, "legislative": true}""";
        var modules = JsonSerializer.Deserialize<ScanModules>(json);

        modules!.Cookies.Should().BeFalse();
        modules.Seo.Should().BeTrue();
        modules.Performance.Should().BeFalse();
        modules.Legislative.Should().BeTrue();
    }

    [Fact]
    public void ScanModules_ShouldDeserialize_WithPartialProperties()
    {
        var json = """{"cookies": false}""";
        var modules = JsonSerializer.Deserialize<ScanModules>(json);

        modules!.Cookies.Should().BeFalse();
        modules.Seo.Should().BeTrue();      // default
        modules.Performance.Should().BeTrue(); // default
        modules.Legislative.Should().BeTrue(); // default
    }

    [Fact]
    public void ScanModules_ShouldDeserialize_EmptyObject()
    {
        var json = """{}""";
        var modules = JsonSerializer.Deserialize<ScanModules>(json);

        modules!.Cookies.Should().BeTrue();
        modules.Seo.Should().BeTrue();
        modules.Performance.Should().BeTrue();
        modules.Legislative.Should().BeTrue();
    }
}
