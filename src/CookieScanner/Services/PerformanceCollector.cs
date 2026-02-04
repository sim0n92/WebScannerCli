using CookieScanner.Models;
using Microsoft.Playwright;

namespace CookieScanner.Services;

public class PerformanceCollector
{
    public static async Task<PerformancePageResult> CollectAsync(IPage page, string url, string host)
    {
        var result = new PerformancePageResult { Url = url };

        try
        {
            // Collect Web Vitals
            var vitals = await page.EvaluateAsync<WebVitalMetrics>(PerformanceAnalyzer.GetWebVitalsScript);
            result.Metrics = vitals ?? new WebVitalMetrics();

            // Collect Resource Metrics
            var resources = await page.EvaluateAsync<ResourceMetrics>(PerformanceAnalyzer.GetResourceMetricsScript);
            result.Resources = resources ?? new ResourceMetrics();

            // Try to get INP via simulated interaction
            try
            {
                var inp = await page.EvaluateAsync<double?>(PerformanceAnalyzer.GetSimulateInteractionScript);
                if (inp.HasValue && inp > 0)
                {
                    result.Metrics.INP = inp;
                }
            }
            catch
            {
                // INP simulation failed, continue without it
            }

            // Calculate score and collect issues
            result.Score = PerformanceAnalyzer.CalculateScore(result.Metrics);
            result.Issues = PerformanceAnalyzer.CollectIssues(result.Metrics, result.Resources);
        }
        catch (Exception ex)
        {
            result.Issues.Add(new PerformanceIssue
            {
                Severity = "error",
                Code = "COLLECTION_ERROR",
                Message = ex.Message
            });
        }

        return result;
    }

    public static PerformanceSummary AggregateResults(List<PerformancePageResult> pages)
    {
        if (pages.Count == 0)
            return new PerformanceSummary();

        var summary = new PerformanceSummary
        {
            AverageScore = (int)pages.Average(p => p.Score),
            PagesAnalyzed = pages.Count
        };

        // Aggregate each metric
        var lcpValues = pages.Where(p => p.Metrics.LCP.HasValue).Select(p => p.Metrics.LCP!.Value).ToList();
        var clsValues = pages.Where(p => p.Metrics.CLS.HasValue).Select(p => p.Metrics.CLS!.Value).ToList();
        var fcpValues = pages.Where(p => p.Metrics.FCP.HasValue).Select(p => p.Metrics.FCP!.Value).ToList();
        var ttfbValues = pages.Where(p => p.Metrics.TTFB.HasValue).Select(p => p.Metrics.TTFB!.Value).ToList();
        var tbtValues = pages.Where(p => p.Metrics.TBT.HasValue).Select(p => p.Metrics.TBT!.Value).ToList();
        var inpValues = pages.Where(p => p.Metrics.INP.HasValue).Select(p => p.Metrics.INP!.Value).ToList();

        summary.CoreWebVitals.LCP = AggregateMetric(lcpValues, WebVitalMetrics.GetLcpStatus);
        summary.CoreWebVitals.CLS = AggregateMetric(clsValues, WebVitalMetrics.GetClsStatus);
        summary.CoreWebVitals.FCP = AggregateMetric(fcpValues, WebVitalMetrics.GetFcpStatus);
        summary.CoreWebVitals.TTFB = AggregateMetric(ttfbValues, WebVitalMetrics.GetTtfbStatus);
        summary.CoreWebVitals.TBT = AggregateMetric(tbtValues, WebVitalMetrics.GetTbtStatus);
        summary.CoreWebVitals.INP = AggregateMetric(inpValues, WebVitalMetrics.GetInpStatus);

        return summary;
    }

    private static MetricSummary AggregateMetric(List<double> values, Func<double, string> getStatus)
    {
        if (values.Count == 0)
            return new MetricSummary { Status = "no-data" };

        var avg = values.Average();
        return new MetricSummary
        {
            Average = Math.Round(avg, 2),
            Min = Math.Round(values.Min(), 2),
            Max = Math.Round(values.Max(), 2),
            Status = getStatus(avg)
        };
    }
}
