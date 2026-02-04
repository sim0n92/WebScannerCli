# Feature: 03-performance-analysis

## Requirements (from user)
**Cieľ:** Performance analýza webu (nadväzuje na feature 02)

**Požadované metriky:**

### Core Web Vitals (Google's kľúčové)
- **LCP** (Largest Contentful Paint) - načítanie hlavného obsahu
- **INP** (Interaction to Next Paint) - odozva na interakciu
- **CLS** (Cumulative Layout Shift) - vizuálna stabilita

### Ďalšie performance metriky
- **TTFB** - čas odpovede servera
- **FCP** - prvý vykreslený obsah
- **TTI** - kedy je stránka interaktívna
- **TBT** - blokovanie main thread
- **Speed Index** - rýchlosť vizuálneho načítania

### Analýza zdrojov
- Celková veľkosť stránky (KB/MB)
- Počet HTTP requestov
- Veľkosť JavaScript / CSS
- Optimalizácia obrázkov (formát, kompresia, lazy loading)
- Fonty (počet, veľkosť, loading strategy)
- Third-party skripty (koľko, ktoré spomaľujú)

### Sieť a server
- HTTP/2 vs HTTP/3
- Kompresia (gzip/brotli)
- Cache headers
- CDN detekcia

### Render-blocking
- Render-blocking CSS/JS
- Critical CSS prítomnosť
- Async/defer na skriptoch

**Rozhodnutia z feature 02:**
- Rozšíriť existujúci scanner (nie nový Docker image)
- Využiť existujúci crawling (maxPages parameter)
- Output: agregovaný summary + per-page detail

## Analysis

### Možnosti implementácie

| Prístup | Výhody | Nevýhody |
|---------|--------|----------|
| **Native Web Vitals** (Playwright) | Žiadne dependencies, rýchle, integrované | Bez accessibility/best practices |
| **Lighthouse CLI** | Kompletné audity, industry štandard | Pomalé (30-60s/stránka), vyžaduje Node.js |
| **Hybrid** | Všetko | Komplexné, pomalé |

### Playwright Performance APIs (čo vieme merať natívne)

**Áno, vieme merať:**
- ✅ LCP (Largest Contentful Paint) - cez PerformanceObserver
- ✅ CLS (Cumulative Layout Shift) - cez PerformanceObserver
- ✅ FCP (First Contentful Paint) - cez Navigation Timing
- ✅ TTFB (Time to First Byte) - cez Navigation Timing
- ✅ DOMContentLoaded, PageLoadTime - cez Navigation Timing
- ✅ Resource metrics (počet, veľkosť, typy) - cez Resource Timing API

**Problematické:**
- ⚠️ INP (Interaction to Next Paint) - vyžaduje reálnu interakciu
- ⚠️ Speed Index - vyžaduje vizuálnu regresiu
- ⚠️ TBT (Total Blocking Time) - vyžaduje long-task detection

### Existujúca architektúra

```
Models/
  SeoModels.cs          → PerformanceModels.cs (nové)
  ScanResult.cs         → pridať Performance property

Services/
  SeoPageAnalyzer.cs    → PerformanceAnalyzer.cs (nové)
  SeoCrawlerService.cs  → integrovať zber metrík do crawl loop
```

### Kľúčové zistenia

1. **Playwright už beží** - môžeme zbierať metriky bez extra overhead
2. **Crawling už funguje** - stačí pridať zber počas existujúceho loop
3. **WaitUntil zmena** - z `DOMContentLoaded` na `NetworkIdle` pre presné metriky
4. **Čas navyše** - ~1-2s per page (čakanie na metriky)

## Proposed Solution

### Prístup: Native Web Vitals (bez Lighthouse)

**Merané metriky:**
- LCP, CLS, FCP, TTFB, TBT - 100% presné
- INP - aproximácia cez simulovaný click
- Speed Index - vynechané (nie je Core Web Vital)

**Architektúra:**
- `PerformanceModels.cs` - dátové modely
- `PerformanceAnalyzer.cs` - JS injection, výpočet skóre
- Integrácia do existujúceho SeoCrawlerService

**Schválené používateľom:** ✓

## Status
- [x] Requirements gathered
- [x] Code analyzed
- [x] Solution proposed
- [x] Plan created
- [x] Development done
- [x] Tested
- [x] Deployed
