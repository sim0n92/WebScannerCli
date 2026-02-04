using CookieScanner.Models;

namespace CookieScanner.Services;

public class CookieCategorizer
{
    private static readonly Dictionary<string, CookieCategory> KnownCookies = new(StringComparer.OrdinalIgnoreCase)
    {
        // Google Analytics
        { "_ga", CookieCategory.Analytics },
        { "_ga_", CookieCategory.Analytics },
        { "_gid", CookieCategory.Analytics },
        { "_gat", CookieCategory.Analytics },
        { "_gat_gtag", CookieCategory.Analytics },
        { "__utma", CookieCategory.Analytics },
        { "__utmb", CookieCategory.Analytics },
        { "__utmc", CookieCategory.Analytics },
        { "__utmz", CookieCategory.Analytics },
        { "__utmv", CookieCategory.Analytics },
        { "_gcl_au", CookieCategory.Marketing },

        // Facebook
        { "_fbp", CookieCategory.Marketing },
        { "_fbc", CookieCategory.Marketing },
        { "fr", CookieCategory.Marketing },

        // Google Ads
        { "_gcl_aw", CookieCategory.Marketing },
        { "_gcl_dc", CookieCategory.Marketing },
        { "IDE", CookieCategory.Marketing },
        { "DSID", CookieCategory.Marketing },
        { "test_cookie", CookieCategory.Marketing },

        // LinkedIn
        { "li_gc", CookieCategory.Marketing },
        { "lidc", CookieCategory.Marketing },
        { "bcookie", CookieCategory.Marketing },
        { "bscookie", CookieCategory.Marketing },
        { "UserMatchHistory", CookieCategory.Marketing },
        { "AnalyticsSyncHistory", CookieCategory.Analytics },

        // Twitter/X
        { "guest_id", CookieCategory.Marketing },
        { "personalization_id", CookieCategory.Marketing },

        // Microsoft/Bing
        { "_uetsid", CookieCategory.Marketing },
        { "_uetvid", CookieCategory.Marketing },
        { "MUID", CookieCategory.Marketing },

        // Hotjar
        { "_hjid", CookieCategory.Analytics },
        { "_hjSessionUser", CookieCategory.Analytics },
        { "_hjSession", CookieCategory.Analytics },
        { "_hjAbsoluteSessionInProgress", CookieCategory.Analytics },
        { "_hjFirstSeen", CookieCategory.Analytics },
        { "_hjIncludedInPageviewSample", CookieCategory.Analytics },
        { "_hjIncludedInSessionSample", CookieCategory.Analytics },

        // Matomo/Piwik
        { "_pk_id", CookieCategory.Analytics },
        { "_pk_ses", CookieCategory.Analytics },
        { "_pk_ref", CookieCategory.Analytics },

        // Adobe Analytics
        { "s_cc", CookieCategory.Analytics },
        { "s_sq", CookieCategory.Analytics },
        { "s_vi", CookieCategory.Analytics },
        { "s_fid", CookieCategory.Analytics },

        // HubSpot
        { "__hssc", CookieCategory.Analytics },
        { "__hssrc", CookieCategory.Analytics },
        { "__hstc", CookieCategory.Analytics },
        { "hubspotutk", CookieCategory.Marketing },

        // Necessary/Functional
        { "PHPSESSID", CookieCategory.Necessary },
        { "JSESSIONID", CookieCategory.Necessary },
        { "ASP.NET_SessionId", CookieCategory.Necessary },
        { "XSRF-TOKEN", CookieCategory.Necessary },
        { "csrf_token", CookieCategory.Necessary },
        { "__cf_bm", CookieCategory.Necessary },
        { "cf_clearance", CookieCategory.Necessary },

        // Consent cookies
        { "cookieconsent_status", CookieCategory.Necessary },
        { "CookieConsent", CookieCategory.Necessary },
        { "OptanonConsent", CookieCategory.Necessary },
        { "OptanonAlertBoxClosed", CookieCategory.Necessary },
        { "euconsent-v2", CookieCategory.Necessary },
        { "didomi_token", CookieCategory.Necessary },

        // Preferences
        { "language", CookieCategory.Preferences },
        { "locale", CookieCategory.Preferences },
        { "lang", CookieCategory.Preferences },
        { "currency", CookieCategory.Preferences },
        { "timezone", CookieCategory.Preferences },
        { "theme", CookieCategory.Preferences },
        { "dark_mode", CookieCategory.Preferences },
    };

    private static readonly List<(string Pattern, CookieCategory Category)> PatternRules =
    [
        // Analytics patterns
        ("_ga", CookieCategory.Analytics),
        ("_gat", CookieCategory.Analytics),
        ("_gid", CookieCategory.Analytics),
        ("analytics", CookieCategory.Analytics),
        ("_hjSession", CookieCategory.Analytics),
        ("_hj", CookieCategory.Analytics),
        ("_pk_", CookieCategory.Analytics),
        ("matomo", CookieCategory.Analytics),
        ("piwik", CookieCategory.Analytics),

        // Marketing patterns
        ("_fbp", CookieCategory.Marketing),
        ("_fbc", CookieCategory.Marketing),
        ("_gcl_", CookieCategory.Marketing),
        ("ads", CookieCategory.Marketing),
        ("advert", CookieCategory.Marketing),
        ("marketing", CookieCategory.Marketing),
        ("track", CookieCategory.Marketing),
        ("pixel", CookieCategory.Marketing),

        // Necessary patterns
        ("session", CookieCategory.Necessary),
        ("csrf", CookieCategory.Necessary),
        ("xsrf", CookieCategory.Necessary),
        ("auth", CookieCategory.Necessary),
        ("token", CookieCategory.Necessary),
        ("consent", CookieCategory.Necessary),
        ("gdpr", CookieCategory.Necessary),
        ("ccpa", CookieCategory.Necessary),

        // Preferences patterns
        ("lang", CookieCategory.Preferences),
        ("locale", CookieCategory.Preferences),
        ("pref", CookieCategory.Preferences),
        ("setting", CookieCategory.Preferences),
    ];

    private static readonly HashSet<string> AnalyticsDomains = new(StringComparer.OrdinalIgnoreCase)
    {
        "google-analytics.com",
        "googletagmanager.com",
        "hotjar.com",
        "clarity.ms",
        "matomo.cloud",
        "analytics.google.com",
        "segment.com",
        "mixpanel.com",
        "amplitude.com",
        "heap.io",
        "fullstory.com",
    };

    private static readonly HashSet<string> MarketingDomains = new(StringComparer.OrdinalIgnoreCase)
    {
        "doubleclick.net",
        "facebook.com",
        "facebook.net",
        "google.com",
        "googleadservices.com",
        "googlesyndication.com",
        "linkedin.com",
        "twitter.com",
        "x.com",
        "bing.com",
        "criteo.com",
        "criteo.net",
        "taboola.com",
        "outbrain.com",
        "adnxs.com",
        "adsrvr.org",
        "rubiconproject.com",
        "pubmatic.com",
        "casalemedia.com",
        "demdex.net",
        "bluekai.com",
        "exelator.com",
        "krxd.net",
        "quantserve.com",
        "scorecardresearch.com",
    };

    public CookieCategory Categorize(string name, string domain)
    {
        // Check exact match first
        if (KnownCookies.TryGetValue(name, out var category))
        {
            return category;
        }

        // Check prefix match for cookies like _ga_XXXXXXXX
        foreach (var (cookieName, cookieCategory) in KnownCookies)
        {
            if (cookieName.EndsWith('_') && name.StartsWith(cookieName, StringComparison.OrdinalIgnoreCase))
            {
                return cookieCategory;
            }
        }

        // Check domain-based categorization
        var cleanDomain = domain.TrimStart('.');

        if (AnalyticsDomains.Any(d => cleanDomain.EndsWith(d, StringComparison.OrdinalIgnoreCase)))
        {
            return CookieCategory.Analytics;
        }

        if (MarketingDomains.Any(d => cleanDomain.EndsWith(d, StringComparison.OrdinalIgnoreCase)))
        {
            return CookieCategory.Marketing;
        }

        // Check pattern-based categorization
        var lowerName = name.ToLowerInvariant();
        foreach (var (pattern, patternCategory) in PatternRules)
        {
            if (lowerName.Contains(pattern, StringComparison.OrdinalIgnoreCase))
            {
                return patternCategory;
            }
        }

        return CookieCategory.Unknown;
    }

    public string GetCategoryString(CookieCategory category)
    {
        return category switch
        {
            CookieCategory.Necessary => "necessary",
            CookieCategory.Preferences => "preferences",
            CookieCategory.Analytics => "analytics",
            CookieCategory.Marketing => "marketing",
            _ => "unknown"
        };
    }
}
