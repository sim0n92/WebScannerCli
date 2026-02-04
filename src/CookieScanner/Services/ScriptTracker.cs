using CookieScanner.Models;
using Microsoft.Playwright;

namespace CookieScanner.Services;

public class ScriptTracker
{
    private static readonly Dictionary<string, (string Name, string Category)> KnownScripts = new(StringComparer.OrdinalIgnoreCase)
    {
        // Google
        { "googletagmanager.com/gtm.js", ("Google Tag Manager", "analytics") },
        { "googletagmanager.com/gtag/js", ("Google Analytics 4", "analytics") },
        { "google-analytics.com/analytics.js", ("Google Analytics UA", "analytics") },
        { "google-analytics.com/ga.js", ("Google Analytics Legacy", "analytics") },
        { "googlesyndication.com/pagead", ("Google Ads", "marketing") },
        { "googleadservices.com/pagead", ("Google Ads Conversion", "marketing") },
        { "doubleclick.net", ("DoubleClick", "marketing") },

        // Facebook/Meta
        { "connect.facebook.net/en_US/fbevents.js", ("Facebook Pixel", "marketing") },
        { "connect.facebook.net/signals", ("Facebook Pixel", "marketing") },
        { "facebook.com/tr", ("Facebook Tracking", "marketing") },

        // Microsoft
        { "clarity.ms/tag", ("Microsoft Clarity", "analytics") },
        { "bat.bing.com", ("Bing Ads", "marketing") },

        // LinkedIn
        { "snap.licdn.com/li.lms-analytics", ("LinkedIn Insight", "marketing") },
        { "linkedin.com/px", ("LinkedIn Pixel", "marketing") },

        // Twitter/X
        { "static.ads-twitter.com", ("Twitter Ads", "marketing") },
        { "analytics.twitter.com", ("Twitter Analytics", "analytics") },

        // Hotjar
        { "static.hotjar.com", ("Hotjar", "analytics") },
        { "hotjar.com/c/hotjar", ("Hotjar", "analytics") },

        // Other analytics
        { "cdn.segment.com/analytics.js", ("Segment", "analytics") },
        { "cdn.mxpnl.com", ("Mixpanel", "analytics") },
        { "cdn.amplitude.com", ("Amplitude", "analytics") },
        { "plausible.io/js", ("Plausible", "analytics") },
        { "js.hs-scripts.com", ("HubSpot", "marketing") },
        { "js.hs-analytics.net", ("HubSpot Analytics", "analytics") },

        // Advertising
        { "criteo.net", ("Criteo", "marketing") },
        { "criteo.com", ("Criteo", "marketing") },
        { "taboola.com", ("Taboola", "marketing") },
        { "outbrain.com", ("Outbrain", "marketing") },
        { "adnxs.com", ("AppNexus", "marketing") },
        { "adsrvr.org", ("The Trade Desk", "marketing") },
        { "rubiconproject.com", ("Rubicon", "marketing") },
        { "pubmatic.com", ("PubMatic", "marketing") },
        { "quantserve.com", ("Quantcast", "analytics") },
        { "scorecardresearch.com", ("Scorecard Research", "analytics") },

        // TikTok
        { "analytics.tiktok.com", ("TikTok Pixel", "marketing") },

        // Pinterest
        { "pintrk", ("Pinterest Tag", "marketing") },
        { "ct.pinterest.com", ("Pinterest Conversion", "marketing") },

        // Snapchat
        { "sc-static.net/scevent.min.js", ("Snapchat Pixel", "marketing") },
    };

    private readonly HashSet<string> _trackedUrls = [];

    public void TrackRequest(IRequest request)
    {
        var url = request.Url;
        if (request.ResourceType == "script" && !string.IsNullOrEmpty(url))
        {
            _trackedUrls.Add(url);
        }
    }

    public List<ScriptInfo> GetTrackedScripts()
    {
        var result = new List<ScriptInfo>();

        foreach (var url in _trackedUrls)
        {
            var (name, category) = IdentifyScript(url);
            if (name != null)
            {
                result.Add(new ScriptInfo
                {
                    Url = url,
                    Name = name,
                    Category = category
                });
            }
        }

        return result;
    }

    public void Clear()
    {
        _trackedUrls.Clear();
    }

    private static (string? Name, string Category) IdentifyScript(string url)
    {
        foreach (var (pattern, info) in KnownScripts)
        {
            if (url.Contains(pattern, StringComparison.OrdinalIgnoreCase))
            {
                return (info.Name, info.Category);
            }
        }

        return (null, "unknown");
    }

    public static async Task<GoogleConsentModeInfo> DetectGoogleConsentModeAsync(IPage page)
    {
        var result = new GoogleConsentModeInfo();

        try
        {
            // Check for gtag consent command or dataLayer consent
            var consentInfo = await page.EvaluateAsync<ConsentModeResult?>(@"() => {
                const result = { detected: false, version: null, defaultSettings: {} };

                // Check dataLayer for consent default/update commands
                if (window.dataLayer && Array.isArray(window.dataLayer)) {
                    for (const item of window.dataLayer) {
                        if (item && item[0] === 'consent') {
                            result.detected = true;
                            if (item[1] === 'default' && item[2]) {
                                result.defaultSettings = item[2];
                                // Check for v2 signals
                                if ('ad_user_data' in item[2] || 'ad_personalization' in item[2]) {
                                    result.version = 'v2';
                                } else {
                                    result.version = 'v1';
                                }
                            }
                        }
                    }
                }

                // Check for google_tag_data consent state
                if (window.google_tag_data && window.google_tag_data.ics) {
                    result.detected = true;
                    if (!result.version) {
                        const entries = window.google_tag_data.ics.entries || {};
                        if ('ad_user_data' in entries || 'ad_personalization' in entries) {
                            result.version = 'v2';
                        } else {
                            result.version = 'v1';
                        }
                    }
                }

                // Check for gtag function with consent
                if (typeof window.gtag === 'function') {
                    result.detected = true;
                }

                return result.detected ? result : null;
            }");

            if (consentInfo != null)
            {
                result.Detected = consentInfo.Detected;
                result.Version = consentInfo.Version;
                result.DefaultSettings = consentInfo.DefaultSettings;
            }
        }
        catch
        {
            // JavaScript evaluation failed
        }

        return result;
    }

    private class ConsentModeResult
    {
        public bool Detected { get; set; }
        public string? Version { get; set; }
        public Dictionary<string, string>? DefaultSettings { get; set; }
    }
}
