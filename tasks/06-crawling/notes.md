# Feature: 06-crawling

## Requirements (from user)
- Na začiatku celého procesu sa musí odohrať crawling
- Crawling zistí aké všetky stránky zadaná URL obsahuje
- Treba pridať nový parameter `discoveryLimit` - max počet stránok pre discovery
- `discoveryLimit` je ODLIŠNÝ od `maxPages`:
  - `discoveryLimit` = koľko stránok discovery NÁJDE (nový)
  - `maxPages` = koľko stránok akcie SPRACUJÚ (existujúci)

## Analysis

### Aktuálny stav
**Poradie operácií:**
1. Cookie analýza (fázy 1-4) na base URL
2. Crawling (SeoCrawlerService) - objaví všetky stránky
3. Legislative scan - používa objavené URL

### Problém
Crawling beží AŽ PO cookie analýze. User chce crawling NA ZAČIATKU.

### Existujúci kód
- `SeoCrawlerService.CrawlAsync()` - už existuje crawling logika
- `ScanRequest.MaxPages` - už existuje limit (default: 100, max: 500)
- Crawling kontroluje sitemap, robots.txt, objavuje interné linky

### Čo treba zmeniť
Zmeniť poradie v `CookieScannerService.ScanAsync()`:
```
STARÉ: Cookies → Crawl → Legislative
NOVÉ:  Crawl → Cookies → Legislative
```

## Proposed Solution

### Nový input model
```json
{
  "url": "https://example.com",
  "discoveryLimit": 200,  // NOVÝ - max stránok pre discovery (default: 200?)
  "maxPages": 50,         // EXISTUJÚCI - max stránok pre akcie
  "modules": { ... }
}
```

### Dva odlišné limity
| Parameter | Účel | Default | Max |
|-----------|------|---------|-----|
| `discoveryLimit` | Koľko stránok discovery NÁJDE | 0 (nebeží) | žiadny |
| `maxPages` | Koľko stránok akcie SPRACUJÚ | 100 | 500 |

### Logika discoveryLimit
- `0` (default) = **CELÝ PROGRAM NEBEŽÍ** - vracia chybu
- `> 0` = discovery beží a nájde max N stránok, potom ostatné operácie
- Discovery je **povinný prvý krok** - základ všetkého
- **BREAKING CHANGE** - staré requesty bez discoveryLimit nebudú fungovať

### Nové poradie operácií
```
1. Browser štart
2. DISCOVERY (používa discoveryLimit) ← NOVÉ!
   - Nájde všetky stránky webu (max discoveryLimit)
   - Uloží zoznam URL do result.DiscoveredUrls
3. Cookie analýza (na base URL)
4. SEO/Performance (spracuje max maxPages z discovered)
5. Legislative scan (používa discovered URLs)
```

### Potrebné zmeny
1. **ScanRequest.cs** - pridať `DiscoveryLimit` property
2. **ScanResult.cs** - pridať `DiscoveredUrls` list
3. **CookieScannerService.cs** - reordering + discovery fáza
4. **SeoCrawlerService.cs** - upraviť aby používal `discoveryLimit` pre discovery

## Status
- [x] Requirements gathered
- [x] Code analyzed
- [x] Solution proposed
- [x] Plan created
- [x] Development done (TDDAB 1-6 complete, 154 tests passing)
- [x] Tested (154/154 tests passing)
- [x] Deployed (merged to master)
