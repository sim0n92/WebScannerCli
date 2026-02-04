# Feature: 04-legislative-scan

## Requirements (from user)
- Overiť či web má v poriadku GDPR compliance
- Overiť privacy policy
- Overiť cookies compliance
- User nevie presne čo všetko legislatíva vyžaduje - potrebuje research

**Technický prístup (od usera):**
- Využiť Gemini AI na:
  1. Nájdenie stránky kde sú tieto informácie (privacy policy, cookies policy, atď.) - ak vôbec existuje
  2. Analýza obsahu stránky s dobrým promptom pre compliance check

## Analysis

### Čo už máme
- Cookie detection a kategorizácia (necessary, analytics, marketing, etc.)
- Consent banner detection (accept/reject testing)
- Script tracking
- Google Consent Mode detection
- SEO a Performance analysis

### Čo chýba
- **Žiadna Gemini integrácia** - treba vybudovať od nuly
- **Žiadna legislative analýza** - nový modul

### GDPR/Legislative Requirements (2026)
Podľa aktuálnej legislatívy web musí mať:

**Cookie Consent:**
- Accept a Reject tlačidlá s **rovnakou prominenciou** (veľkosť, farba, pozícia)
- Blokovať non-essential cookies **pred súhlasom**
- Unbundled consent (user môže prijať analytics ale odmietnuť marketing)

**Privacy Policy musí obsahovať:**
- Kategórie zbieraných dát (mená, emaily, IP adresy...)
- Ako sa dáta zbierajú (cookies, formuláre, tracking pixels)
- Účel spracovania dát
- Tretie strany s ktorými sa dáta zdieľajú
- Práva používateľa (prístup, výmaz, portabilita)
- Kontaktné údaje pre privacy otázky
- Doba uchovávania dát

**Cookie Policy musí obsahovať:**
- Typy cookies a ich účel
- Doba platnosti cookies
- Ako spravovať/odmietnuť cookies

### Technický prístup

1. **GeminiService** - HTTP klient pre Gemini API
   - Potrebuje API key (z environment variable)

2. **LegislativeScanner** - hlavná logika
   - Vstup: zoznam URL (z discovery), obsah stránok
   - Krok 1: Gemini nájde privacy/cookie policy stránky
   - Krok 2: Stiahne obsah týchto stránok
   - Krok 3: Gemini analyzuje compliance

3. **LegislativeResult** - model pre výsledky
   - privacyPolicyFound: bool
   - privacyPolicyUrl: string
   - cookiePolicyFound: bool
   - cookiePolicyUrl: string
   - complianceScore: int (0-100)
   - issues: list of detected problems
   - recommendations: list of fixes

## Proposed Solution

### Schválený prístup
1. **GeminiService** - HTTP klient s presnými JSON schémami
2. **LegislativeScanner** - orchestrácia (find policies → fetch → analyze)
3. **LegislativeResult** - štruktúrovaný výstup

### Gemini IO Contract
- **Prompt 1**: find_policy_pages → { privacyPolicyUrl, cookiePolicyUrl, termsUrl, confidence }
- **Prompt 2**: analyze_compliance → { complianceScore, issues[], recommendations[] }

### Issue Codes (definované)
- PP_* pre Privacy Policy issues
- CP_* pre Cookie Policy issues
- CB_* pre Consent Banner issues

**Schválené používateľom:** Áno

## Status
- [x] Requirements gathered
- [x] Code analyzed
- [x] Solution proposed
- [x] Plan created
- [x] Development done (All 6 TDDAB blocks completed)
- [x] Tested (125 tests passing - verified before deploy)
- [x] Deployed (merged to master fb5cf49, pushed to remote)
