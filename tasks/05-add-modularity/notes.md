# Feature: 05-add-modularity

## Requirements (from user)
- Ability to run the CLI tool with selective operations enabled
- User can choose which scan types to execute (e.g., only cookies, only SEO, only performance)
- Examples mentioned: "iba cookies, iba seo, iba performance"

## Analysis

### Current Input Model (ScanRequest.cs)
```json
{
  "url": "string (required)",
  "maxPages": 100,              // 1-500, controls SEO/perf crawl depth
  "geminiApiKey": "string?"     // enables legislative scan
}
```

### Current Scan Operations
1. **Cookies & Consent Banner** - ALWAYS runs (core functionality)
2. **SEO Analysis** - runs when `maxPages > 0`
3. **Performance Analysis** - runs when `maxPages > 0`
4. **Legislative Compliance** - runs when `geminiApiKey` provided

### Key Files
- `ScanRequest.cs` - input model (needs modification)
- `CookieScannerService.cs` - main orchestrator (needs conditional logic)
- `SeoCrawlerService.cs` - SEO/Performance crawling
- `LegislativeScanner.cs` - compliance analysis

### Current Problem
No way to selectively enable/disable scan types. User cannot say "only cookies" or "only SEO".

## Proposed Solution
Add optional `modules` object to input JSON to enable/disable specific scan modules:

```json
{
  "url": "https://example.com",
  "modules": {
    "cookies": true,      // default: true
    "seo": true,          // default: true
    "performance": true,  // default: true
    "legislative": true   // default: true (still requires geminiApiKey)
  }
}
```

Backward compatible - no `modules` field = all enabled.

## Status
- [x] Requirements gathered
- [x] Code analyzed
- [x] Solution proposed
- [x] Plan created
- [x] Development done
- [x] Tested (138 tests passed)
- [x] Deployed (merged to master)
