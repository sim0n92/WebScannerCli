§MBEL:5.0

[Project]
@name::ProcessExecutor
@alias::CookieScanner
@type::CliTool
@lang::CSharp
@framework::net9.0

[Vision]
@purpose::ScanWebsites→DetectCookies+ConsentBanners+SEO+Performance
@compliance::ProcessClassSpec{v1.0}

[ProblemsSolved]
@cookies::Detect+Categorize{analytics|marketing|necessary}
@consent::DetectBanner+TestAccept+TestReject
@scripts::TrackBeforeAfterConsent
@seo::AnalyzePages{title|description|h1|canonical|images|links|structuredData}
@performance::CoreWebVitals{LCP|CLS|FCP|TTFB|TBT|INP}+Resources

[SuccessCriteria]
✓specCompliance%100
✓cookieDetection::Accurate
✓consentBanner::Recognition
✓docker::ContainerizedExecution
✓seoAnalysis::WholeWebsite{crawling+sitemap}
✓performanceMetrics::CoreWebVitals{nativeBrowser}
