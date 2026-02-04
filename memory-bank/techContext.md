§MBEL:5.0

[Stack]
@runtime::net9.0
@browser::Microsoft.Playwright{v1.49.0}
@testing::xUnit{v2.6.2}+FluentAssertions{v6.12.0}

[Structure]
src/CookieScannerCli.sln
src/CookieScanner/{Models+Services}
src/CookieScannerCli/Program.cs
src/CookieScannerCli/Infrastructure/{ExitCodes+FileLogger+ProcessOutput}
src/CookieScannerCli.Tests/

[Models]
ScanResult::cookies+seo+performance
SeoModels::SeoResult+SeoPageResult+SeoIssue
PerformanceModels::PerformanceResult+WebVitalMetrics+ResourceMetrics

[Services]
CookieScannerService::MainOrchestrator
SeoCrawlerService::SEO+Performance{combined}
SeoPageAnalyzer::HTMLAnalysis{static}
PerformanceAnalyzer::JSScripts+Scoring{static}
PerformanceCollector::MetricsCollection+Aggregation

[Commands]
@build::dotnet build src/CookieScannerCli.sln
@test::dotnet test src/
@run::echo '{"url":"..."}' | dotnet run --project src/CookieScannerCli

[Docker]
@image::cookie-scanner:1.2.0
@build::docker build -t cookie-scanner:1.2.0 .
@run::echo '{"url":"...","maxPages":10}' | docker run -i cookie-scanner:1.2.0
@runWithLogs::echo '{"url":"..."}' | docker run -i -v /path:/logs cookie-scanner:1.2.0
@baseImage::mcr.microsoft.com/dotnet/runtime:9.0
@playwrightDeps::libnss3+libatk+libcups+libdrm+libxkbcommon+...

[Dependencies]
Microsoft.Playwright::BrowserAutomation
System.Text.Json::Serialization{builtin}

[Environment]
@LOG_LEVEL::Debug|Info|Warning|Error{default:Info}
@EXECUTION_ID::UUID{systemProvided}
@logPath::/logs/events.log

[Files]
Dockerfile::ProductionBuild{multistage}
Dockerfile.test::DevelopmentBuild{withTests}
manifest.json::ProcessClassSpec{stdin+stdout+logging}
README.md::UsageDocumentation
