§MBEL:5.0

[Architecture]
Docker{CookieScannerCli}
stdin{JSON}→Program.cs→stdout{JSONLines}
Program.cs→CookieScannerService→Playwright
Logs→/logs/events.log

[ProcessClassContract]
@type::stdin
@input::stdin{singleJSON,UTF8}
@output::stdout{JSONLines:progress|result|error}
@logging::file{/logs/events.log}
@exitCodes::0success|1generic|2input|4dependency

[DataFlow]
ReadStdin→ParseJSON→ValidateRequest
→InitPlaywright→NavigateURL
→ScanCookiesBefore→DetectConsentBanner
→AcceptConsent→ScanAfter
→RejectConsent→ScanAfter
→CalculateSummary
→SEOCrawl{DOMContentLoaded→AnalyzePage→ExtractLinks}
→PerformanceCrawl{WaitLoad→CollectMetrics}
→AggregateResults→OutputResult

[OutputPatterns]
Progress::{"type":"progress","percent":N,"message":"..."}
Result::{"type":"result","data":{cookies,seo,performance}}
Error::{"type":"error","code":"...","message":"..."}

[LogFormat]
Format::Serilog{timestamp[LEVEL]message{data}}
Levels::DBG|INF|WRN|ERR

[Components]
Program.cs::ReadStdin+ParseJSON+Validate+Coordinate+WriteOutput+ExitCode
CookieScannerService::BrowserLifecycle+CookieCollection+ProgressReporting
SeoCrawlerService::Crawl+SEO+Performance{combined}
SeoPageAnalyzer::HTML→SeoPageResult{static}
PerformanceAnalyzer::JSScripts+ScoreCalculation+IssueDetection{static}
PerformanceCollector::CollectAsync+AggregateResults
WebCrawler::Sitemap+LinkExtraction+Normalization
FileLogger::WriteFile+RespectLogLevel+SerilogFormat
ProcessOutput::WriteJSONLines{progress|result|error}

[WaitStrategies]
CookieScanning::DOMContentLoaded{fast,reliable}
SEOAnalysis::DOMContentLoaded{HTML ready}
PerformanceAnalysis::Load+2sBuffer{metricsSettle}
