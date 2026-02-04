# Cookie Scanner

Process Class (type: `stdin`) that scans websites for cookies and consent banners.

## Usage

```bash
echo '{"url":"https://example.com"}' | docker run -i \
    -v /tmp/logs:/logs \
    -e LOG_LEVEL=Info \
    cookie-scanner:1.0.0
```

## Input

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `url` | string | Yes | URL of the website to scan (must be absolute HTTP/HTTPS) |

Example:
```json
{"url":"https://example.com"}
```

## Output

The process emits JSON Lines on stdout:

```json
{"type":"progress","percent":10,"message":"Validating input..."}
{"type":"progress","percent":20,"message":"Starting browser..."}
{"type":"progress","percent":50,"message":"Detecting consent banner..."}
{"type":"progress","percent":100,"message":"Done"}
{"type":"result","data":{"url":"https://example.com","scanDate":"2026-02-02T12:00:00Z","hasConsentBanner":true,...}}
```

## Exit Codes

| Code | Meaning |
|------|---------|
| 0 | Success |
| 1 | Generic error |
| 2 | Input error (invalid JSON, missing URL, invalid URL format) |
| 4 | Dependency error (browser/network failure) |

## Environment Variables

| Variable | Values | Default | Description |
|----------|--------|---------|-------------|
| `LOG_LEVEL` | Debug, Info, Warning, Error | Info | Logging verbosity |

## Build

```bash
docker build -t cookie-scanner:1.0.0 .
```

## Test

```bash
cd src && dotnet test
```
