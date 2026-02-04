# Feature: 02-extended-web-scanner

## Requirements (from user)
**Cieľ:** Komplexné zhodnotenie webu ako celku

**Typy analýz (v poradí priorít):**
1. ✅ **Legislatívna analýza** - cookies, consent banners (už máme v 01)
2. 🎯 **SEO analýza** - optimalizácia pre vyhľadávače (TÁTO FEATURE)
3. ⏳ **Performance analýza** - rýchlosť, Core Web Vitals (feature 03)
4. ❌ **AI Search analýza** - vyhodené (user nemá znalosti)

**Rozhodnutia:**
- Postup po fázach (menšie PR)
- SEO prvé, Performance potom
- Rozšíriť existujúci scanner (nie nový Docker image)

**Crawling (UPDATED):**
- Crawlovať celý web, nie len 1 URL
- Max stránok: konfigurovateľné, default 100
- Zdroj URL: sitemap.xml + crawl interných linkov
- Output: agregovaný summary + per-page detail

**Nový Input:**
```json
{
  "url": "https://example.com",
  "maxPages": 100
}
```

**Nový Output:**
```json
{
  "url": "...",
  "cookies": { ... },
  "seo": {
    "summary": { "score": 75, "pagesScanned": 42, "topIssues": [...] },
    "pages": [
      { "url": "/", "score": 80, "issues": [...] },
      { "url": "/about", "score": 70, "issues": [...] }
    ]
  }
}
```

## Analysis

### Existujúci kód
- `CookieScannerService.cs` - hlavná logika scanovania
- `ScanResult` model - výstupný objekt
- Playwright browser už beží, môžeme pridať SEO checks bez extra overhead

### SEO Checks (implementovateľné)
| Check | Metóda | Priorita |
|-------|--------|----------|
| Title tag | `page.Title()` | P1 |
| Meta description | `querySelector('meta[name=description]')` | P1 |
| H1 tag (počet, obsah) | `querySelectorAll('h1')` | P1 |
| Heading hierarchy | `querySelectorAll('h1,h2,h3,h4,h5,h6')` | P2 |
| Image alt texts | `querySelectorAll('img')` | P2 |
| Canonical URL | `querySelector('link[rel=canonical]')` | P1 |
| robots.txt | HTTP fetch `/robots.txt` | P1 |
| sitemap.xml | HTTP fetch `/sitemap.xml` | P2 |
| Meta robots | `querySelector('meta[name=robots]')` | P1 |
| Open Graph tags | `querySelectorAll('meta[property^=og:]')` | P3 |
| Structured data | `querySelectorAll('script[type="application/ld+json"]')` | P2 |
| Internal/external links | `querySelectorAll('a[href]')` | P2 |
| Mobile viewport | `querySelector('meta[name=viewport]')` | P1 |
| Lang attribute | `document.documentElement.lang` | P1 |

### Nástroje
- Playwright (už máme) - všetko potrebné
- Žiadne nové dependencies

## Proposed Solution

### Nové súbory
1. `src/CookieScanner/Services/SeoScannerService.cs` - SEO scanning logika
2. `src/CookieScanner/Models/SeoResult.cs` - výstupný model

### Upravené súbory
1. `src/CookieScanner/Models/ScanResult.cs` - pridať `SeoResult Seo` property
2. `src/CookieScanner/Services/CookieScannerService.cs` - zavolať SEO scanner
3. `manifest.json` - aktualizovať output schema

### Nový output (rozšírenie)
```json
{
  "url": "...",
  "scanDate": "...",
  "cookies": { ... },           // existujúce
  "consentBanner": { ... },     // existujúce
  "seo": {                      // NOVÉ
    "title": { "value": "...", "length": 55, "status": "ok|warning|error" },
    "description": { "value": "...", "length": 150, "status": "ok|warning|error" },
    "h1": { "count": 1, "values": ["..."], "status": "ok|warning|error" },
    "canonical": { "value": "...", "status": "ok|missing" },
    "robots": { "index": true, "follow": true },
    "viewport": { "present": true, "content": "..." },
    "lang": { "value": "sk", "status": "ok|missing" },
    "images": { "total": 10, "withAlt": 8, "withoutAlt": 2 },
    "links": { "internal": 25, "external": 5 },
    "structuredData": { "present": true, "types": ["Organization", "WebPage"] },
    "robotsTxt": { "exists": true, "allowsCrawling": true },
    "sitemap": { "exists": true, "url": "/sitemap.xml" },
    "score": 85,
    "issues": [
      { "severity": "error", "message": "Missing meta description" },
      { "severity": "warning", "message": "Title too long (>60 chars)" }
    ]
  }
}
```

### Estimovaná náročnosť
- TDDAB bloky: ~5-6
- Testy: ~20-30
- Čas: 2-3 hodiny práce

## Status
- [x] Requirements gathered
- [x] Code analyzed
- [x] Solution proposed
- [x] Plan created
- [x] Development done (all 8 TDDAB blocks)
- [x] Tested (68 tests, all passing)
- [ ] Deployed
