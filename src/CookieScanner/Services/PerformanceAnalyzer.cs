using CookieScanner.Models;

namespace CookieScanner.Services;

public static class PerformanceAnalyzer
{
    public static string GetWebVitalsScript => @"
        (async () => {
            const vitals = {
                lcp: null,
                cls: 0,
                fcp: null,
                ttfb: null,
                tbt: 0,
                inp: null,
                domContentLoaded: null,
                pageLoadTime: null
            };

            // Navigation Timing
            const navEntry = performance.getEntriesByType('navigation')[0];
            if (navEntry) {
                vitals.ttfb = navEntry.responseStart - navEntry.fetchStart;
                vitals.domContentLoaded = navEntry.domContentLoadedEventEnd;
                vitals.pageLoadTime = navEntry.loadEventEnd;
            }

            // First Contentful Paint
            const fcpEntry = performance.getEntriesByName('first-contentful-paint')[0];
            if (fcpEntry) vitals.fcp = fcpEntry.startTime;

            return new Promise(resolve => {
                // LCP Observer
                try {
                    new PerformanceObserver((list) => {
                        const entries = list.getEntries();
                        if (entries.length > 0) {
                            vitals.lcp = entries[entries.length - 1].renderTime ||
                                        entries[entries.length - 1].loadTime;
                        }
                    }).observe({ type: 'largest-contentful-paint', buffered: true });
                } catch (e) {}

                // CLS Observer
                try {
                    new PerformanceObserver((list) => {
                        for (const entry of list.getEntries()) {
                            if (!entry.hadRecentInput) vitals.cls += entry.value;
                        }
                    }).observe({ type: 'layout-shift', buffered: true });
                } catch (e) {}

                // TBT (Long Tasks)
                try {
                    new PerformanceObserver((list) => {
                        for (const entry of list.getEntries()) {
                            if (entry.duration > 50) {
                                vitals.tbt += entry.duration - 50;
                            }
                        }
                    }).observe({ type: 'longtask', buffered: true });
                } catch (e) {}

                // First Input (for INP approximation)
                try {
                    new PerformanceObserver((list) => {
                        const entry = list.getEntries()[0];
                        if (entry) vitals.inp = entry.processingStart - entry.startTime;
                    }).observe({ type: 'first-input', buffered: true });
                } catch (e) {}

                // Allow metrics to settle
                setTimeout(() => resolve(vitals), 2000);
            });
        })()
    ";

    public static string GetResourceMetricsScript => @"
        (() => {
            const resources = performance.getEntriesByType('resource');
            const metrics = {
                totalRequests: resources.length,
                totalSize: 0,
                jsSize: 0, jsCount: 0,
                cssSize: 0, cssCount: 0,
                imageSize: 0, imageCount: 0,
                fontSize: 0, fontCount: 0,
                otherSize: 0, otherCount: 0,
                thirdPartyRequests: 0,
                thirdPartySize: 0
            };

            const currentHost = window.location.host;

            for (const r of resources) {
                const size = r.transferSize || 0;
                metrics.totalSize += size;

                // Check if third-party
                try {
                    const url = new URL(r.name);
                    if (url.host !== currentHost) {
                        metrics.thirdPartyRequests++;
                        metrics.thirdPartySize += size;
                    }
                } catch (e) {}

                // Categorize by type
                const type = r.initiatorType;
                if (type === 'script' || r.name.endsWith('.js')) {
                    metrics.jsSize += size;
                    metrics.jsCount++;
                } else if (type === 'css' || type === 'link' || r.name.endsWith('.css')) {
                    metrics.cssSize += size;
                    metrics.cssCount++;
                } else if (type === 'img' || /\.(png|jpg|jpeg|gif|webp|svg|ico)$/i.test(r.name)) {
                    metrics.imageSize += size;
                    metrics.imageCount++;
                } else if (/\.(woff2?|ttf|otf|eot)$/i.test(r.name)) {
                    metrics.fontSize += size;
                    metrics.fontCount++;
                } else {
                    metrics.otherSize += size;
                    metrics.otherCount++;
                }
            }

            return metrics;
        })()
    ";

    public static string GetSimulateInteractionScript => @"
        (async () => {
            return new Promise(resolve => {
                let inp = null;

                const observer = new PerformanceObserver((list) => {
                    const entry = list.getEntries()[0];
                    if (entry) inp = entry.duration;
                });

                try {
                    observer.observe({ type: 'event', buffered: false, durationThreshold: 0 });
                } catch (e) {
                    resolve(null);
                    return;
                }

                // Simulate click
                const clickable = document.querySelector('button, a, [onclick]') || document.body;
                clickable.click();

                setTimeout(() => resolve(inp), 500);
            });
        })()
    ";

    public static int CalculateScore(WebVitalMetrics metrics)
    {
        var weights = new (double? value, Func<double, string> getStatus, int weight)[]
        {
            (metrics.LCP, WebVitalMetrics.GetLcpStatus, 25),
            (metrics.CLS, WebVitalMetrics.GetClsStatus, 25),
            (metrics.FCP, WebVitalMetrics.GetFcpStatus, 15),
            (metrics.TTFB, WebVitalMetrics.GetTtfbStatus, 10),
            (metrics.TBT, WebVitalMetrics.GetTbtStatus, 15),
            (metrics.INP, WebVitalMetrics.GetInpStatus, 10)
        };

        var totalWeight = 0;
        var totalScore = 0;

        foreach (var (value, getStatus, weight) in weights)
        {
            if (value.HasValue)
            {
                totalWeight += weight;
                var status = getStatus(value.Value);
                totalScore += status switch
                {
                    "good" => weight,
                    "needs-improvement" => weight / 2,
                    _ => 0
                };
            }
        }

        return totalWeight > 0 ? (int)Math.Round(100.0 * totalScore / totalWeight) : 0;
    }

    public static List<PerformanceIssue> CollectIssues(WebVitalMetrics metrics, ResourceMetrics resources)
    {
        var issues = new List<PerformanceIssue>();

        // LCP issues
        if (metrics.LCP.HasValue)
        {
            var status = WebVitalMetrics.GetLcpStatus(metrics.LCP.Value);
            if (status != "good")
            {
                issues.Add(new PerformanceIssue
                {
                    Severity = status == "poor" ? "error" : "warning",
                    Code = "SLOW_LCP",
                    Message = $"Largest Contentful Paint is {status} ({metrics.LCP:F0}ms)",
                    Metric = "LCP",
                    Value = metrics.LCP,
                    Threshold = 2500
                });
            }
        }

        // CLS issues
        if (metrics.CLS.HasValue && WebVitalMetrics.GetClsStatus(metrics.CLS.Value) != "good")
        {
            var status = WebVitalMetrics.GetClsStatus(metrics.CLS.Value);
            issues.Add(new PerformanceIssue
            {
                Severity = status == "poor" ? "error" : "warning",
                Code = "HIGH_CLS",
                Message = $"Cumulative Layout Shift is {status} ({metrics.CLS:F3})",
                Metric = "CLS",
                Value = metrics.CLS,
                Threshold = 0.1
            });
        }

        // FCP issues
        if (metrics.FCP.HasValue && WebVitalMetrics.GetFcpStatus(metrics.FCP.Value) != "good")
        {
            var status = WebVitalMetrics.GetFcpStatus(metrics.FCP.Value);
            issues.Add(new PerformanceIssue
            {
                Severity = status == "poor" ? "error" : "warning",
                Code = "SLOW_FCP",
                Message = $"First Contentful Paint is {status} ({metrics.FCP:F0}ms)",
                Metric = "FCP",
                Value = metrics.FCP,
                Threshold = 1800
            });
        }

        // TTFB issues
        if (metrics.TTFB.HasValue && WebVitalMetrics.GetTtfbStatus(metrics.TTFB.Value) != "good")
        {
            var status = WebVitalMetrics.GetTtfbStatus(metrics.TTFB.Value);
            issues.Add(new PerformanceIssue
            {
                Severity = status == "poor" ? "error" : "warning",
                Code = "SLOW_TTFB",
                Message = $"Time to First Byte is {status} ({metrics.TTFB:F0}ms)",
                Metric = "TTFB",
                Value = metrics.TTFB,
                Threshold = 800
            });
        }

        // TBT issues
        if (metrics.TBT.HasValue && WebVitalMetrics.GetTbtStatus(metrics.TBT.Value) != "good")
        {
            var status = WebVitalMetrics.GetTbtStatus(metrics.TBT.Value);
            issues.Add(new PerformanceIssue
            {
                Severity = status == "poor" ? "error" : "warning",
                Code = "HIGH_TBT",
                Message = $"Total Blocking Time is {status} ({metrics.TBT:F0}ms)",
                Metric = "TBT",
                Value = metrics.TBT,
                Threshold = 200
            });
        }

        // INP issues
        if (metrics.INP.HasValue && WebVitalMetrics.GetInpStatus(metrics.INP.Value) != "good")
        {
            var status = WebVitalMetrics.GetInpStatus(metrics.INP.Value);
            issues.Add(new PerformanceIssue
            {
                Severity = status == "poor" ? "error" : "warning",
                Code = "SLOW_INP",
                Message = $"Interaction to Next Paint is {status} ({metrics.INP:F0}ms)",
                Metric = "INP",
                Value = metrics.INP,
                Threshold = 200
            });
        }

        // Resource issues
        if (resources.JsSize > 1_000_000)  // > 1MB
        {
            issues.Add(new PerformanceIssue
            {
                Severity = resources.JsSize > 2_000_000 ? "error" : "warning",
                Code = "LARGE_JS",
                Message = $"JavaScript bundle too large ({resources.JsSize / 1024:F0} KB)",
                Value = resources.JsSize,
                Threshold = 1_000_000
            });
        }

        if (resources.TotalRequests > 100)
        {
            issues.Add(new PerformanceIssue
            {
                Severity = resources.TotalRequests > 200 ? "error" : "warning",
                Code = "TOO_MANY_REQUESTS",
                Message = $"Too many HTTP requests ({resources.TotalRequests})",
                Value = resources.TotalRequests,
                Threshold = 100
            });
        }

        if (resources.ThirdPartySize > 500_000)  // > 500KB
        {
            issues.Add(new PerformanceIssue
            {
                Severity = "warning",
                Code = "HEAVY_THIRD_PARTY",
                Message = $"Third-party resources are heavy ({resources.ThirdPartySize / 1024:F0} KB)",
                Value = resources.ThirdPartySize,
                Threshold = 500_000
            });
        }

        return issues;
    }
}
