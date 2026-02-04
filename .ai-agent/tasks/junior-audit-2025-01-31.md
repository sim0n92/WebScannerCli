# AUDIT COMPLETO - JUNIOR WORKFLOW
**Data:** 2025-01-31
**Auditor:** Claude Opus 4.5
**Scopo:** Preparazione per uso lunedì

---

## Executive Summary

Analizzati tutti i **15 comandi junior**, il **mindset**, il **Protocol D**, e il **contratto j-settings.md**.

Il sistema è ben strutturato ma ha diversi problemi che potrebbero bloccare o confondere utenti non tecnici.

---

## PROBLEMI CRITICI (Blockers)

### 1. ChromeDevTools MCP - Dipendenza Non Documentata

**Files:** `j-test-browser.md:17-19`, `j-e2e.md:63-67`

```markdown
mcp__chrome-devtools__navigate_page
mcp__chrome-devtools__take_snapshot
mcp__chrome-devtools__click
```

**Problema:** Questi comandi richiedono che il server MCP ChromeDevTools sia installato e configurato. Se non c'è:
- Il comando fallisce silenziosamente
- L'utente non sa cosa fare
- Non c'è fallback

**Fix proposto:**
1. Documentare in `j-setup` che ChromeDevTools MCP è opzionale
2. Aggiungere `@frontend-method: chromedevtools|manual`
3. Se MCP non disponibile → istruzioni per test manuale

**Obiezioni utente:**
<!-- Spazio per obiezioni -->

---

### 2. j-bug Auto-Deploy Senza Conferma

**File:** `j-bug.md:148`

```bash
git checkout {@main-branch} && git merge bugfix/NN-xxx
git push origin {@main-branch}
{@deploy-script}  # ← Esegue deploy automaticamente!
```

**Problema:** Dopo il merge, esegue deploy automaticamente. Se l'utente:
- Vuole solo testare in staging
- Ha paura del deploy
- Vuole revisione prima

Non ha scelta - deploya e basta.

**Fix proposto:** Chiedere conferma prima del deploy:
```
Bug fixed and merged to main.
Do you want to deploy now? (y/n)
```

**Obiezioni utente:**
<!-- Spazio per obiezioni -->

---

### 3. Gap nella State Machine - DEPLOY State

**Files:** `j-close.md:53,59-63`, `junior.md:57-58`

La state machine dice:
```
TEST → j-close → DEPLOY → IDLE
```

Ma `j-close.md` fa:
1. Step 8: `@state::DEPLOY`
2. Step 9: Salta direttamente a `@state::IDLE`

**Problema:** Se il deploy fallisce a metà:
- Lo stato è DEPLOY ma il comando è finito
- j-continue non sa come riprendere
- L'utente è bloccato

**Fix proposto:**
- Se deploy fallisce → resta in DEPLOY, mostra errore, suggerisci retry
- Aggiungere `j-deploy-retry` o gestire in j-continue

**Obiezioni utente:**
<!-- Spazio per obiezioni -->

---

## PROBLEMI ALTI (Da fixare)

### 4. Percorsi Hardcoded per E2E Tests

**Files:** `j-e2e.md:32,37,43-44`, `j-e2e-generate.md:41`

```markdown
tests/e2e/template.md      ← Hardcoded
tests/e2e/results/         ← Hardcoded
```

Ma `j-settings.md` non ha `@test-e2e-path`.

**Fix proposto:** Aggiungere a j-settings.md:
```
@test-e2e: tests/e2e/
```

**Obiezioni utente:**
<!-- Spazio per obiezioni -->

---

### 5. Nessuna Gestione Errori Git

**Files:** Tutti i j-*.md

Esempio da `j-close.md:43`:
```bash
git merge feature/NN-feature-name
```

Se ci sono conflitti → il merge fallisce, ma il comando dice "If conflicts → resolve together with user" senza spiegare COME.

**Fix proposto:** Aggiungere istruzioni passo-passo per conflitti:
```
If you see "CONFLICT" message:
1. DON'T PANIC
2. Tell me which files have conflicts
3. I'll help you resolve them one by one
4. After resolving, say "resolved"
```

**Obiezioni utente:**
<!-- Spazio per obiezioni -->

---

### 6. Nessuna Istruzione di Rollback

**File:** `j-deploy.md:65`

```
If something wrong → rollback with git revert
```

Utente non tecnico: "cos'è git revert?"

**Fix proposto:** Aggiungere sezione rollback in j-deploy:
```
## If Deploy Breaks Something

Tell me "rollback" and I will:
1. Find the last working commit
2. Create a revert commit
3. Deploy the revert

You don't need to know git commands - just say "rollback".
```

**Obiezioni utente:**
<!-- Spazio per obiezioni -->

---

### 7. Tracking MB Inconsistente: @bug vs @feature

**Files:** `j-bug.md:64`, `j-new-feature.md:71`

```markdown
# j-bug
@bug::NN-bug-description
@branch::bugfix/NN-bug-description

# j-new-feature
@feature::NN-feature-name
@branch::feature/NN-feature-name
```

**Problema:** j-continue deve gestire entrambi, ma legge solo `@feature` (linea 21).

**Fix proposto:** Unificare a `@current-task::` o aggiornare j-continue per controllare entrambi.

**Obiezioni utente:**
<!-- Spazio per obiezioni -->

---

## PROBLEMI MEDI

### 8. Model Selection Non Documentato

| Comando | Model |
|---------|-------|
| j-bug | **opus** |
| j-review-plan | **opus** |
| Tutti gli altri | sonnet |

**Perché?** Non documentato. Se gli utenti pagano per uso, opus costa di più.

**Fix proposto:** Aggiungere commento nel frontmatter:
```yaml
model: opus  # Requires deep analysis / debugging
```

**Obiezioni utente:**
<!-- Spazio per obiezioni -->

---

### 9. j-continue Non Gestisce Stato Corrotto

**File:** `j-continue.md:20-25`

Se `@state` ha valore invalido o `@feature` non esiste?
- Nessuna validazione
- Potrebbe crashare o comportarsi male

**Fix proposto:** Aggiungere validazione:
```
If @state is not valid → "State corrupted. Run j-status to check."
If @feature folder doesn't exist → "Feature folder missing. What happened?"
```

**Obiezioni utente:**
<!-- Spazio per obiezioni -->

---

### 10. Nessuna Conferma Prima di Creare Branch

**Files:** `j-new-feature.md:34-39`, `j-bug.md:29-33`

Crea branch immediatamente dopo che l'utente dice il nome.
Se typo → branch con nome sbagliato esiste già.

**Fix proposto:** Confermare prima:
```
I'll create:
- Branch: feature/04-user-profile
- Folder: tasks/04-user-profile/

Is the name correct? (y/n)
```

**Obiezioni utente:**
<!-- Spazio per obiezioni -->

---

### 11. Validazione Stato Mancante

**File:** `j-develop.md:11-16`

Dice "Pre-check" ma non verifica che `@state` sia PLAN.
Utente potrebbe fare j-develop da LISTEN → confusione.

**Fix proposto:** Controllare stato e bloccare se non appropriato:
```
if @state != PLAN:
  "You need to complete LISTEN → ANALYZE → PROPOSE → PLAN first."
  "Current state: {@state}. Run j-continue to proceed properly."
```

**Obiezioni utente:**
<!-- Spazio per obiezioni -->

---

## PROBLEMI MINORI / SUGGERIMENTI

| # | File | Issue | Suggerimento |
|---|------|-------|--------------|
| 12 | j-status.md | Non mostra ultimo commit | Aggiungere hash commit |
| 13 | j-setup.md:27-30 | Usa `find` invece di Glob | Cambiare a pattern Glob |
| 14 | j-close.md:43 | Merge senza `--no-ff` | Documentare scelta o rendere configurabile |
| 15 | j-save.md | Non gestisce push fallito | Aggiungere retry o messaggio |
| 16 | j-poc.md:107 | Non aggiorna MB | j-continue non troverà POC in corso |
| 17 | j-close.md | Non controlla se già su main | Aggiungere check |
| 18 | j-setup.md:33-43 | Lingue limitate | Aggiungere Kotlin, Scala, Go |
| 19 | j-e2e.md:22-26 | Assume endpoint /health | Rendere configurabile |
| 20 | j-new-feature.md:38 | Push immediato | Potrebbe essere prematuro |

**Obiezioni utente generali:**
<!-- Spazio per obiezioni -->

---

## CHECKLIST PRE-LANCIO

### Must Fix (Prima di lunedì)
- [ ] Documentare dipendenza ChromeDevTools o aggiungere fallback manual
- [ ] j-bug: chiedere conferma prima di deploy
- [ ] Gestire deploy failure (non saltare a IDLE)
- [ ] Aggiungere istruzioni per conflitti git
- [ ] Aggiungere rollback instructions per non-tecnici

### Should Fix (Prima settimana)
- [ ] Unificare @bug/@feature in MB
- [ ] Aggiungere @test-e2e a j-settings.md
- [ ] Validare stato prima di eseguire comandi
- [ ] Conferma prima di creare branch

### Nice to Have (Quando c'è tempo)
- [ ] Documentare perché opus vs sonnet
- [ ] j-status mostra commit hash
- [ ] j-poc aggiorna MB per j-continue

---

## DECISIONI FINALI

| Issue | Decisione | Note |
|-------|-----------|------|
| 1. ChromeDevTools | OBBLIGATORIO + check | j-setup detecta, j-test/j-e2e bloccano se manca |
| 2. j-bug auto-deploy | RIMOSSO | j-bug si ferma dopo fix, serve j-close/j-deploy |
| 3. DEPLOY state | GESTITO | Se deploy fail → resta in DEPLOY, escalation senior |
| 4. E2E paths | CONFIGURABILE | Aggiunto @test-e2e in j-settings.md, default ok |
| 5. Git errors | ESCALATION | Conflitti → senior, non gestiti da junior |
| 6. Rollback | ESCALATION | Deploy fail → senior (futuro: auto-rollback) |
| 7. @bug vs @feature | MANTENUTI | j-continue legge entrambi, cartella sempre in @tasks |
| 8. Model selection | j-new-feature→opus | Opus per: j-bug, j-review-plan, j-new-feature |
| 9. Corrupted state | VALIDAZIONE | j-continue controlla stato valido + cartella esiste |
| 10. Branch confirm | AGGIUNTO | Conferma prima di creare branch/folder |
| 11. State validation | AGGIUNTO | j-develop controlla @state prima di procedere |
| 13. find vs Glob | NESSUNA MODIFICA | find ok per setup una tantum |
| 18. Lingue | AGGIUNTE | Kotlin, Scala, Elixir, Ruby, PHP |
| 19. Health endpoint | CONFIGURABILE | Aggiunto @health-endpoint in j-settings.md |
| 20. Push immediato | NESSUNA MODIFICA | Va bene per junior |

---

## FILE MODIFICATI

- `trash/j-settings.md` - Aggiunto: @test-e2e, @health-endpoint, @chromedevtools
- `j-setup.md` - Lingue aggiuntive, detect ChromeDevTools, nuove voci template
- `j-new-feature.md` - model→opus, conferma prima di creare branch
- `j-bug.md` - Rimosso auto-deploy, conferma prima di creare branch
- `j-continue.md` - Validazione stato, legge @feature OR @bug
- `j-develop.md` - Check @state prima di procedere
- `j-close.md` - Escalation conflitti, gestione deploy fail
- `j-deploy.md` - Escalation deploy fail
- `j-test-browser.md` - Check ChromeDevTools
- `j-e2e.md` - Check ChromeDevTools, usa @test-e2e, usa @health-endpoint
- `j-e2e-generate.md` - Usa @test-e2e

---

## NOTE AGGIUNTIVE

Audit completato il 2025-01-31.
Tutte le modifiche applicate e pronte per uso lunedì.
