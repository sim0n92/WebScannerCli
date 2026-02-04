using System.Text.RegularExpressions;
using CookieScanner.Models;

namespace CookieScanner.Services;

public static partial class SeoPageAnalyzer
{
    public static SeoPageResult AnalyzePage(string html, string url, string host)
    {
        var result = new SeoPageResult
        {
            Url = url,
            Title = ExtractTitle(html),
            Description = ExtractDescription(html),
            H1 = ExtractH1(html),
            Canonical = ExtractCanonical(html),
            Viewport = ExtractViewport(html),
            Lang = ExtractLang(html),
            Robots = ExtractRobotsMeta(html),
            Images = ExtractImages(html),
            Links = ExtractLinks(html, host),
            StructuredData = ExtractStructuredData(html)
        };

        CollectIssues(result);
        result.Score = CalculateScore(result);

        return result;
    }

    public static TitleInfo ExtractTitle(string html)
    {
        var match = TitleRegex().Match(html);
        var info = new TitleInfo();

        if (match.Success)
        {
            info.Value = match.Groups[1].Value.Trim();
            info.Length = info.Value.Length;
        }

        info.UpdateStatus();
        return info;
    }

    public static DescriptionInfo ExtractDescription(string html)
    {
        var match = DescriptionRegex().Match(html);
        if (!match.Success) match = DescriptionRegex2().Match(html);

        var info = new DescriptionInfo();

        if (match.Success)
        {
            info.Value = match.Groups[1].Value.Trim();
            info.Length = info.Value.Length;
        }

        info.UpdateStatus();
        return info;
    }

    public static H1Info ExtractH1(string html)
    {
        var matches = H1Regex().Matches(html);
        var info = new H1Info
        {
            Count = matches.Count,
            Values = matches.Select(m => System.Net.WebUtility.HtmlDecode(m.Groups[1].Value.Trim())).ToList()
        };

        info.UpdateStatus();
        return info;
    }

    public static CanonicalInfo ExtractCanonical(string html)
    {
        var match = CanonicalRegex().Match(html);
        if (!match.Success) match = CanonicalRegex2().Match(html);

        return new CanonicalInfo
        {
            Value = match.Success ? match.Groups[1].Value : null,
            Status = match.Success ? "ok" : "missing"
        };
    }

    public static ViewportInfo ExtractViewport(string html)
    {
        var match = ViewportRegex().Match(html);
        if (!match.Success) match = ViewportRegex2().Match(html);

        return new ViewportInfo
        {
            Present = match.Success,
            Content = match.Success ? match.Groups[1].Value : null,
            Status = match.Success ? "ok" : "missing"
        };
    }

    public static LangInfo ExtractLang(string html)
    {
        var match = LangRegex().Match(html);
        return new LangInfo
        {
            Value = match.Success ? match.Groups[1].Value : null,
            Status = match.Success ? "ok" : "missing"
        };
    }

    public static RobotsInfo ExtractRobotsMeta(string html)
    {
        var match = RobotsMetaRegex().Match(html);
        if (!match.Success) match = RobotsMetaRegex2().Match(html);

        var info = new RobotsInfo();

        if (match.Success)
        {
            var content = match.Groups[1].Value.ToLower();
            info.Content = content;
            info.Index = !content.Contains("noindex");
            info.Follow = !content.Contains("nofollow");
        }

        return info;
    }

    public static ImagesInfo ExtractImages(string html)
    {
        var images = ImgRegex().Matches(html);
        var withAlt = 0;
        var withoutAlt = 0;

        foreach (Match img in images)
        {
            var altMatch = AltRegex().Match(img.Value);
            if (altMatch.Success && !string.IsNullOrWhiteSpace(altMatch.Groups[1].Value))
                withAlt++;
            else
                withoutAlt++;
        }

        return new ImagesInfo
        {
            Total = images.Count,
            WithAlt = withAlt,
            WithoutAlt = withoutAlt,
            Status = withoutAlt == 0 ? "ok" : "warning"
        };
    }

    public static LinksInfo ExtractLinks(string html, string host)
    {
        var links = LinkRegex().Matches(html);
        var internalCount = 0;
        var externalCount = 0;

        foreach (Match link in links)
        {
            var href = link.Groups[1].Value;
            if (string.IsNullOrEmpty(href) || href.StartsWith('#') || href.StartsWith("javascript:"))
                continue;

            if (href.StartsWith('/') || href.Contains(host))
                internalCount++;
            else if (href.StartsWith("http"))
                externalCount++;
            else
                internalCount++;
        }

        return new LinksInfo
        {
            Internal = internalCount,
            External = externalCount,
            Total = internalCount + externalCount
        };
    }

    public static StructuredDataInfo ExtractStructuredData(string html)
    {
        var scripts = JsonLdRegex().Matches(html);
        var types = new List<string>();

        foreach (Match script in scripts)
        {
            var typeMatches = TypeRegex().Matches(script.Groups[1].Value);
            foreach (Match typeMatch in typeMatches)
            {
                types.Add(typeMatch.Groups[1].Value);
            }
        }

        return new StructuredDataInfo
        {
            Present = types.Count > 0,
            Types = types.Distinct().ToList()
        };
    }

    public static int CalculateScore(SeoPageResult result)
    {
        var checks = new[]
        {
            (result.Title.Status, 15),
            (result.Description.Status, 15),
            (result.H1.Status, 10),
            (result.Canonical.Status, 10),
            (result.Viewport.Status, 15),
            (result.Lang.Status, 5),
            (result.Images.Status, 10),
            (result.StructuredData.Present ? "ok" : "missing", 10),
            (result.Links.Internal > 0 ? "ok" : "warning", 10)
        };

        var score = 0;
        foreach (var (status, points) in checks)
        {
            score += status switch
            {
                "ok" => points,
                "warning" => points / 2,
                _ => 0
            };
        }

        return score;
    }

    private static void CollectIssues(SeoPageResult result)
    {
        result.Issues.Clear();

        if (result.Title.Status == "error")
            result.Issues.Add(new SeoIssue { Severity = "error", Code = "MISSING_TITLE", Message = "Page is missing a title tag" });
        else if (result.Title.Status == "warning")
            result.Issues.Add(new SeoIssue { Severity = "warning", Code = "TITLE_LENGTH", Message = $"Title length ({result.Title.Length}) is not optimal (50-60 chars)" });

        if (result.Description.Status == "error")
            result.Issues.Add(new SeoIssue { Severity = "error", Code = "MISSING_DESCRIPTION", Message = "Page is missing meta description" });
        else if (result.Description.Status == "warning")
            result.Issues.Add(new SeoIssue { Severity = "warning", Code = "DESCRIPTION_LENGTH", Message = $"Description length ({result.Description.Length}) is not optimal (120-160 chars)" });

        if (result.H1.Status == "error")
            result.Issues.Add(new SeoIssue { Severity = "error", Code = "MISSING_H1", Message = "Page is missing H1 tag" });
        else if (result.H1.Status == "warning")
            result.Issues.Add(new SeoIssue { Severity = "warning", Code = "MULTIPLE_H1", Message = $"Page has {result.H1.Count} H1 tags (should be 1)" });

        if (result.Canonical.Status == "missing")
            result.Issues.Add(new SeoIssue { Severity = "warning", Code = "MISSING_CANONICAL", Message = "Page is missing canonical URL" });

        if (result.Viewport.Status == "missing")
            result.Issues.Add(new SeoIssue { Severity = "error", Code = "MISSING_VIEWPORT", Message = "Page is missing viewport meta tag (not mobile-friendly)" });

        if (result.Lang.Status == "missing")
            result.Issues.Add(new SeoIssue { Severity = "warning", Code = "MISSING_LANG", Message = "HTML element is missing lang attribute" });

        if (result.Images.WithoutAlt > 0)
            result.Issues.Add(new SeoIssue { Severity = "warning", Code = "IMAGES_NO_ALT", Message = $"{result.Images.WithoutAlt} images are missing alt text" });

        if (!result.StructuredData.Present)
            result.Issues.Add(new SeoIssue { Severity = "info", Code = "NO_STRUCTURED_DATA", Message = "No structured data (JSON-LD) found" });
    }

    // Regex patterns (both attribute orders)
    [GeneratedRegex(@"<title[^>]*>([^<]*)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex TitleRegex();

    [GeneratedRegex(@"<meta\s+name=[""']description[""']\s+content=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex DescriptionRegex();

    [GeneratedRegex(@"<meta\s+content=[""']([^""']*)[""']\s+name=[""']description[""']", RegexOptions.IgnoreCase)]
    private static partial Regex DescriptionRegex2();

    [GeneratedRegex(@"<h1[^>]*>(.*?)</h1>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex H1Regex();

    [GeneratedRegex(@"<link\s+rel=[""']canonical[""']\s+href=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex CanonicalRegex();

    [GeneratedRegex(@"<link\s+href=[""']([^""']*)[""']\s+rel=[""']canonical[""']", RegexOptions.IgnoreCase)]
    private static partial Regex CanonicalRegex2();

    [GeneratedRegex(@"<meta\s+name=[""']viewport[""']\s+content=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex ViewportRegex();

    [GeneratedRegex(@"<meta\s+content=[""']([^""']*)[""']\s+name=[""']viewport[""']", RegexOptions.IgnoreCase)]
    private static partial Regex ViewportRegex2();

    [GeneratedRegex(@"<html[^>]*\slang=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex LangRegex();

    [GeneratedRegex(@"<meta\s+name=[""']robots[""']\s+content=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex RobotsMetaRegex();

    [GeneratedRegex(@"<meta\s+content=[""']([^""']*)[""']\s+name=[""']robots[""']", RegexOptions.IgnoreCase)]
    private static partial Regex RobotsMetaRegex2();

    [GeneratedRegex(@"<img\s[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex ImgRegex();

    [GeneratedRegex(@"alt=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex AltRegex();

    [GeneratedRegex(@"<a\s[^>]*href=[""']([^""']*)[""']", RegexOptions.IgnoreCase)]
    private static partial Regex LinkRegex();

    [GeneratedRegex(@"<script\s+type=[""']application/ld\+json[""'][^>]*>(.*?)</script>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex JsonLdRegex();

    [GeneratedRegex(@"""@type""\s*:\s*""([^""]+)""")]
    private static partial Regex TypeRegex();
}
