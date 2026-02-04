using CookieScanner.Services;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Services;

public class SeoPageAnalyzerTests
{
    [Fact]
    public void ExtractTitle_WithValidTitle_ShouldReturnTitleInfo()
    {
        var html = "<html><head><title>Test Page Title</title></head></html>";
        var result = SeoPageAnalyzer.ExtractTitle(html);

        result.Value.Should().Be("Test Page Title");
        result.Length.Should().Be(15);
    }

    [Fact]
    public void ExtractTitle_WithMissingTitle_ShouldReturnErrorStatus()
    {
        var html = "<html><head></head></html>";
        var result = SeoPageAnalyzer.ExtractTitle(html);

        result.Value.Should().BeNull();
        result.Status.Should().Be("error");
    }

    [Fact]
    public void ExtractDescription_WithValidMeta_ShouldReturnDescriptionInfo()
    {
        var html = """<html><head><meta name="description" content="This is a test description."></head></html>""";
        var result = SeoPageAnalyzer.ExtractDescription(html);

        result.Value.Should().Be("This is a test description.");
    }

    [Fact]
    public void ExtractH1_WithSingleH1_ShouldReturnOkStatus()
    {
        var html = "<html><body><h1>Main Heading</h1></body></html>";
        var result = SeoPageAnalyzer.ExtractH1(html);

        result.Count.Should().Be(1);
        result.Status.Should().Be("ok");
    }

    [Fact]
    public void ExtractH1_WithMultipleH1_ShouldReturnWarningStatus()
    {
        var html = "<html><body><h1>First</h1><h1>Second</h1></body></html>";
        var result = SeoPageAnalyzer.ExtractH1(html);

        result.Count.Should().Be(2);
        result.Status.Should().Be("warning");
    }

    [Fact]
    public void ExtractCanonical_WithCanonicalLink_ShouldReturnUrl()
    {
        var html = """<html><head><link rel="canonical" href="https://example.com/page"></head></html>""";
        var result = SeoPageAnalyzer.ExtractCanonical(html);

        result.Value.Should().Be("https://example.com/page");
        result.Status.Should().Be("ok");
    }

    [Fact]
    public void ExtractViewport_WithViewportMeta_ShouldReturnPresent()
    {
        var html = """<html><head><meta name="viewport" content="width=device-width, initial-scale=1"></head></html>""";
        var result = SeoPageAnalyzer.ExtractViewport(html);

        result.Present.Should().BeTrue();
        result.Status.Should().Be("ok");
    }

    [Fact]
    public void ExtractLang_WithLangAttribute_ShouldReturnLanguage()
    {
        var html = """<html lang="sk"><head></head></html>""";
        var result = SeoPageAnalyzer.ExtractLang(html);

        result.Value.Should().Be("sk");
        result.Status.Should().Be("ok");
    }

    [Fact]
    public void ExtractRobotsMeta_WithNoindex_ShouldReturnFalseIndex()
    {
        var html = """<html><head><meta name="robots" content="noindex, follow"></head></html>""";
        var result = SeoPageAnalyzer.ExtractRobotsMeta(html);

        result.Index.Should().BeFalse();
        result.Follow.Should().BeTrue();
    }

    [Fact]
    public void ExtractImages_ShouldCountAltPresence()
    {
        var html = """
            <html><body>
                <img src="a.jpg" alt="Image A">
                <img src="b.jpg">
                <img src="c.jpg" alt="">
            </body></html>
            """;
        var result = SeoPageAnalyzer.ExtractImages(html);

        result.Total.Should().Be(3);
        result.WithAlt.Should().Be(1);
        result.WithoutAlt.Should().Be(2);
    }

    [Fact]
    public void ExtractLinks_ShouldCategorizeInternalExternal()
    {
        var html = """
            <html><body>
                <a href="/page1">Internal</a>
                <a href="https://example.com/page2">Internal absolute</a>
                <a href="https://other.com">External</a>
            </body></html>
            """;
        var result = SeoPageAnalyzer.ExtractLinks(html, "example.com");

        result.Internal.Should().Be(2);
        result.External.Should().Be(1);
    }

    [Fact]
    public void ExtractStructuredData_WithJsonLd_ShouldDetectTypes()
    {
        var html = """
            <html><head>
                <script type="application/ld+json">{"@type": "Organization"}</script>
            </head></html>
            """;
        var result = SeoPageAnalyzer.ExtractStructuredData(html);

        result.Present.Should().BeTrue();
        result.Types.Should().Contain("Organization");
    }

    [Fact]
    public void AnalyzePage_ShouldReturnCompleteSeoPageResult()
    {
        var html = """
            <html lang="en">
            <head>
                <title>Test Page</title>
                <meta name="description" content="Test description">
                <meta name="viewport" content="width=device-width">
                <link rel="canonical" href="https://example.com">
            </head>
            <body>
                <h1>Main Title</h1>
                <img src="test.jpg" alt="Test">
                <a href="/page">Link</a>
            </body>
            </html>
            """;

        var result = SeoPageAnalyzer.AnalyzePage(html, "https://example.com", "example.com");

        result.Url.Should().Be("https://example.com");
        result.Title.Value.Should().Be("Test Page");
        result.H1.Count.Should().Be(1);
        result.Score.Should().BeGreaterThan(0);
    }

    [Fact]
    public void CalculateScore_WithAllGood_ShouldReturn100()
    {
        var page = new CookieScanner.Models.SeoPageResult
        {
            Url = "https://example.com",
            Title = new CookieScanner.Models.TitleInfo { Status = "ok" },
            Description = new CookieScanner.Models.DescriptionInfo { Status = "ok" },
            H1 = new CookieScanner.Models.H1Info { Status = "ok" },
            Canonical = new CookieScanner.Models.CanonicalInfo { Status = "ok" },
            Viewport = new CookieScanner.Models.ViewportInfo { Status = "ok" },
            Lang = new CookieScanner.Models.LangInfo { Status = "ok" },
            Images = new CookieScanner.Models.ImagesInfo { Status = "ok" },
            StructuredData = new CookieScanner.Models.StructuredDataInfo { Present = true },
            Links = new CookieScanner.Models.LinksInfo { Internal = 5 }
        };

        var score = SeoPageAnalyzer.CalculateScore(page);
        score.Should().Be(100);
    }
}
