# CookieScannerCli - Usage

echo '{"url":"https://rakyta.sk/"}' | dotnet run --project CookieScannerCli

## Build
```bash
dotnet build
```

## Run
```bash
echo '{"url":"https://example.com"}' | dotnet run --project CookieScannerCli
```

## Examples

### Scan a simple website
```bash
echo '{"url":"https://example.com"}' | dotnet run --project CookieScannerCli
```

### Scan a website with cookies
```bash
echo '{"url":"https://www.google.com"}' | dotnet run --project CookieScannerCli
```

### Using input file
```bash
dotnet run --project CookieScannerCli < input.json
```

Where `input.json` contains:
```json
{
  "url": "https://example.com"
}
```

### Save output to file
```bash
echo '{"url":"https://example.com"}' | dotnet run --project CookieScannerCli > result.json
```

## Output Format

```json
{
  "url": "https://example.com",
  "scanDate": "2026-02-01T19:00:00Z",
  "hasConsentBanner": true,
  "consentBanner": {
    "detected": true,
    "type": "OneTrust",
    "blocksBeforeConsent": true
  },
  "cookiesBeforeConsent": [...],
  "cookiesAfterAccept": [...],
  "cookiesAfterReject": [...],
  "summary": {
    "totalCookies": 15,
    "necessary": 3,
    "preferences": 1,
    "analytics": 5,
    "marketing": 6,
    "unknown": 0,
    "blocksCorrectly": true
  }
}
```
