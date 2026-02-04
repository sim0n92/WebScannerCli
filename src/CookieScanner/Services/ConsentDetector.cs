using CookieScanner.Models;
using Microsoft.Playwright;

namespace CookieScanner.Services;

public class ConsentDetector
{
    private static readonly List<CmpDefinition> CmpDefinitions =
    [
        new CmpDefinition
        {
            Name = "OneTrust",
            DetectionSelectors = ["#onetrust-consent-sdk", "#onetrust-banner-sdk"],
            AcceptSelectors = ["#onetrust-accept-btn-handler"],
            RejectSelectors = ["#onetrust-reject-all-handler"]
        },
        new CmpDefinition
        {
            Name = "CookieBot",
            DetectionSelectors = ["#CybotCookiebotDialog"],
            AcceptSelectors = ["#CybotCookiebotDialogBodyLevelButtonLevelOptinAllowAll", "#CybotCookiebotDialogBodyButtonAccept"],
            RejectSelectors = ["#CybotCookiebotDialogBodyButtonDecline"]
        },
        new CmpDefinition
        {
            Name = "Quantcast",
            DetectionSelectors = [".qc-cmp2-container"],
            AcceptSelectors = [".qc-cmp2-summary-buttons button[mode='primary']"],
            RejectSelectors = [".qc-cmp2-summary-buttons button[mode='secondary']"]
        },
        new CmpDefinition
        {
            Name = "Didomi",
            DetectionSelectors = ["#didomi-host", "#didomi-notice"],
            AcceptSelectors = ["#didomi-notice-agree-button"],
            RejectSelectors = ["#didomi-notice-disagree-button"]
        },
        new CmpDefinition
        {
            Name = "Osano",
            DetectionSelectors = [".osano-cm-window"],
            AcceptSelectors = [".osano-cm-accept-all"],
            RejectSelectors = [".osano-cm-deny"]
        },
        new CmpDefinition
        {
            Name = "CookieYes",
            DetectionSelectors = [".cky-consent-container"],
            AcceptSelectors = [".cky-btn-accept"],
            RejectSelectors = [".cky-btn-reject"]
        },
        new CmpDefinition
        {
            Name = "Complianz",
            DetectionSelectors = [".cmplz-cookiebanner"],
            AcceptSelectors = [".cmplz-accept"],
            RejectSelectors = [".cmplz-deny"]
        },
        new CmpDefinition
        {
            Name = "Klaro",
            DetectionSelectors = [".klaro"],
            AcceptSelectors = [".cm-btn-accept-all"],
            RejectSelectors = [".cm-btn-decline"]
        },
        new CmpDefinition
        {
            Name = "Iubenda",
            DetectionSelectors = ["#iubenda-cs-banner"],
            AcceptSelectors = [".iubenda-cs-accept-btn"],
            RejectSelectors = [".iubenda-cs-reject-btn"]
        },
    ];

    private static readonly List<string> GenericAcceptPatterns =
    [
        "accept all", "accept cookies", "allow all", "agree", "i agree", "got it",
        "prijať", "súhlasím", "akceptovať", "povoliť",
        "přijmout", "souhlasím",
        "akzeptieren", "zustimmen",
        "accepter", "j'accepte",
        "aceptar",
    ];

    private static readonly List<string> GenericRejectPatterns =
    [
        "reject all", "decline", "deny", "only necessary", "only essential",
        "odmietnuť", "len nevyhnutné",
        "odmítnout", "pouze nezbytné",
        "ablehnen", "nur notwendige",
        "refuser",
        "rechazar",
    ];

    private CmpDefinition? _detectedCmp;

    public async Task<ConsentBannerInfo> DetectAsync(IPage page)
    {
        var result = new ConsentBannerInfo();
        _detectedCmp = null;
        IElementHandle? bannerElement = null;

        // Check for known CMPs first
        foreach (var cmp in CmpDefinitions)
        {
            foreach (var selector in cmp.DetectionSelectors)
            {
                var element = await page.QuerySelectorAsync(selector);
                if (element != null)
                {
                    try
                    {
                        if (await element.IsVisibleAsync())
                        {
                            result.Detected = true;
                            result.Type = cmp.Name;
                            _detectedCmp = cmp;
                            bannerElement = element;
                            break;
                        }
                    }
                    catch { }
                }
            }
            if (result.Detected) break;
        }

        // Heuristic detection for unknown CMPs
        if (!result.Detected)
        {
            bannerElement = await DetectGenericBannerAsync(page);
            if (bannerElement != null)
            {
                result.Detected = true;
                result.Type = "Generic/Unknown";
            }
        }

        // Get banner text
        if (bannerElement != null)
        {
            try
            {
                var text = await bannerElement.TextContentAsync();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    // Normalize whitespace
                    result.BannerText = string.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
                }
            }
            catch { }
        }

        return result;
    }

    private static async Task<IElementHandle?> DetectGenericBannerAsync(IPage page)
    {
        var selectors = new[] { "[class*='cookie']", "[id*='cookie']", "[class*='consent']", "[id*='consent']" };

        foreach (var selector in selectors)
        {
            var elements = await page.QuerySelectorAllAsync(selector);
            foreach (var element in elements)
            {
                try
                {
                    if (await element.IsVisibleAsync())
                    {
                        var text = await element.TextContentAsync() ?? "";
                        if (text.Contains("cookie", StringComparison.OrdinalIgnoreCase))
                        {
                            return element;
                        }
                    }
                }
                catch { }
            }
        }

        return null;
    }

    public async Task<bool> TryAcceptAsync(IPage page)
    {
        // If we detected a known CMP, use only its selectors
        if (_detectedCmp != null)
        {
            foreach (var selector in _detectedCmp.AcceptSelectors)
            {
                if (await TryClickAsync(page, selector))
                    return true;
            }
        }

        // Fall back to text-based search
        return await TryClickByTextAsync(page, GenericAcceptPatterns);
    }

    public async Task<bool> TryRejectAsync(IPage page)
    {
        // If we detected a known CMP, use only its selectors
        if (_detectedCmp != null)
        {
            foreach (var selector in _detectedCmp.RejectSelectors)
            {
                if (await TryClickAsync(page, selector))
                    return true;
            }
        }

        // Fall back to text-based search
        return await TryClickByTextAsync(page, GenericRejectPatterns);
    }

    private static async Task<bool> TryClickAsync(IPage page, string selector)
    {
        try
        {
            var element = await page.QuerySelectorAsync(selector);
            if (element != null && await element.IsVisibleAsync())
            {
                await element.ClickAsync();
                return true;
            }
        }
        catch { }
        return false;
    }

    private static async Task<bool> TryClickByTextAsync(IPage page, List<string> patterns)
    {
        // Get all buttons at once
        var buttons = await page.QuerySelectorAllAsync("button, a[role='button'], [role='button']");

        foreach (var button in buttons.Take(50)) // Limit to first 50 buttons
        {
            try
            {
                if (!await button.IsVisibleAsync())
                    continue;

                var text = (await button.TextContentAsync() ?? "").ToLowerInvariant();

                foreach (var pattern in patterns)
                {
                    if (text.Contains(pattern))
                    {
                        await button.ClickAsync();
                        return true;
                    }
                }
            }
            catch { }
        }

        return false;
    }
}

internal class CmpDefinition
{
    public required string Name { get; init; }
    public required string[] DetectionSelectors { get; init; }
    public required string[] AcceptSelectors { get; init; }
    public required string[] RejectSelectors { get; init; }
}
