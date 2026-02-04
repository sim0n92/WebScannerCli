# Piano Fix Junior Workflow Commands

> **⚠️ SUPERSEDED (2025-01-31)**
> Questo piano è stato superato da un approccio migliore:
> - Creato `j-setup.md` - comando interattivo per configurare progetto
> - Creato contratto `j-settings.md` - file di configurazione in project root
> - Aggiornati tutti i 15 j-* commands per leggere da j-settings.md
> - Nessun hardcoding, tutto configurabile dall'utente
>
> Vedi `memory-bank/activeContext.md` per dettagli implementazione.

---

## Obiettivo (ORIGINAL)
Rendere i comandi Junior completamente **generici e template-ready**, rimuovendo tutti i riferimenti project-specific e risolvendo le inconsistenze.

---

## Gap Identificati (7 categorie)

| # | Gap | Severità | File Coinvolti |
|---|-----|----------|----------------|
| 1 | Riferimenti project-specific in junior.md | CRITICO | mind-sets/junior.md |
| 2 | File hardcodati in j-e2e-generate | CRITICO | j-e2e-generate.md |
| 3 | Assunzioni auth in j-e2e | MEDIO | j-e2e.md |
| 4 | Comandi test hardcodati | CRITICO | j-deploy.md, j-close.md, j-bug.md |
| 5 | Model assignments eccessivi | BASSO | j-new-feature.md, j-poc.md |
| 6 | j-poc non traccia stato | MEDIO | j-poc.md, junior.md |
| 7 | Path notation inconsistente | BASSO | Tutti i file |

---

## Piano di Esecuzione

### FASE 1: Generalizzare junior.md (mindset principale)

**File:** `.claude/commands/mind-sets/junior.md`

**Modifiche:**

1. **Linea 77** - Branch names
   ```
   PRIMA:  Branch: `main` or `Sviluppo`
   DOPO:   Branch: main branch (see techContext.md @branches)
   ```

2. **Linea 108-110** - Rimuovere nota Telegram
   ```
   PRIMA:  TEST([TEST<br>BE: dotnet test<br>FE: visual check])
           TEST -->|tests pass<br>j-close| DEPLOY
           **NOTE:** Telegram bot does NOT work locally (it's on Hetzner)
   DOPO:   TEST([TEST<br>BE: see techContext<br>FE: visual check])
           TEST -->|tests pass<br>j-close| DEPLOY
           (rimuovere nota Telegram)
   ```

3. **Linea 115-117** - Deploy generico
   ```
   PRIMA:  DEPLOY([DEPLOY<br>merge main + deploy.sh])
   DOPO:   DEPLOY([DEPLOY<br>merge + deploy script])
   ```

4. **Linee 123-126** - Database section
   ```
   PRIMA:  ### Database
           - Local: Docker container (port 5433)
           - Production (Hetzner): Native PostgreSQL
           - **IMPORTANT:** Migrations are now ADDED...
   DOPO:   ### Database
           - Check `techContext.md [DATABASE]` for local/production setup
           - **IMPORTANT:** Migrations are ADDED, never recreated (if DB is live)
   ```

5. **Linee 128-134** - Migrations section
   ```
   PRIMA:  ### Migrations
           - Script: check `techContext.md` for migration commands
           - **NEVER recreate from zero** - DB is live in production
           - Procedure for entity changes:
             1. Add migration (see techContext.md for command)
             2. Update database (see techContext.md for command)
   DOPO:   ### Migrations
           - See `techContext.md [COMMANDS] @migrations` for commands
           - **Rule:** ADD migrations, never recreate from scratch
           - Follow project-specific migration workflow
   ```

6. **Linee 136-139** - Deploy section
   ```
   PRIMA:  ### Deploy
           - Documentation: `/tools/DEPLOY.md`
           - Script: `/tools/deploy.sh`
           - Server: check `techContext.md` for server details
   DOPO:   ### Deploy
           - Check `techContext.md [DEPLOY]` for:
             - Deploy script location
             - Server details
             - Manual steps if any
   ```

7. **Linee 151-153** - Rimuovere Local Limitations
   ```
   PRIMA:  ### Local Limitations
           - Telegram chatbot does NOT work locally (connected to Hetzner)
   DOPO:   ### Local Limitations
           - Check `techContext.md [LOCAL-DEV]` for what doesn't work locally
   ```

8. **Linee 171-176** - Resources section
   ```
   PRIMA:  ## Resources (relative to project root)
           - Code: `src/`
           - Resources/Docs/POCs: `sources-docs-pocs/`
           - Memory Bank: `memory-bank/`
           - TDDAB reference: `.claude/commands/w-csharp-tddab.md`
   DOPO:   ## Resources (relative to project root)
           - Code: see `techContext.md [STRUCTURE]`
           - Resources/Docs/POCs: `sources-docs-pocs/` (if exists)
           - Memory Bank: `memory-bank/`
           - TDDAB reference: see techContext.md for language-specific file
   ```

---

### FASE 2: Generalizzare j-e2e-generate.md

**File:** `.claude/commands/j-e2e-generate.md`

**Modifiche:**

1. **Linee 13-15** - Read Sources (rimuovere file hardcodati)
   ```
   PRIMA:  Read these files to understand what to test:
           - `tasks/003-use-cases.md` or `tasks/003-use-cases-simple.md`
           - `memory-bank/productContext.md` (features list)
   DOPO:   Read these files to understand what to test:
           - Use case documentation (search in `tasks/` for use-cases*.md)
           - `memory-bank/productContext.md` (features list)
   ```

2. **Linee 18-19** - Extract Test Sections (rimuovere file specifico)
   ```
   PRIMA:  ### 2. Extract Test Sections
           From use cases, create sections:
   DOPO:   ### 2. Extract Test Sections
           From use cases and productContext, create sections based on:
           - Features listed in productContext.md
           - Use cases found in tasks/
   ```

3. **Linee 24-35** - Rimuovere sezioni hardcodate
   ```
   PRIMA:  - **0. Prerequisites** - services running, DB ready
           - **1. Authentication** - login, register, logout
           - **2. Dashboard** - home page elements
           - **3. Calendar** - view, add, edit events
           - **4. Proposals** - create, vote, approve
           - **5. Payments** - add expense, mark paid
           - **6. Chat** - rooms, messages, translate
           - **7. Members** - list, profile, edit
   DOPO:   - **0. Prerequisites** - services running, DB ready
           - **1. Authentication** - login flows (if applicable)
           - **2. Main features** - based on productContext.md
           - **N. Additional features** - one section per major feature

           NOTE: Section names come from YOUR project's features,
           not from this template. Read productContext.md to identify them.
   ```

4. **Linea 106** - Source reference
   ```
   PRIMA:  Source: tasks/003-use-cases.md
   DOPO:   Source: [use case files found in tasks/]
   ```

---

### FASE 3: Generalizzare j-e2e.md

**File:** `.claude/commands/j-e2e.md`

**Modifiche:**

1. **Linee 44-55** - Login Process (generalizzare)
   ```
   PRIMA:  ### 5. Login Process
           Check `memory-bank/techContext.md` for project-specific authentication method.

           **General login flow:**
           1. Navigate to login page
           2. Take snapshot to see login UI elements
           3. Fill credentials or click auth buttons (check techContext for method)
           4. Verify redirect to authenticated area

           **If login fails:**
           - Take screenshot of error
           - Ask user: "Login failed. Can you complete it manually? Say 'done' when ready."
   DOPO:   ### 5. Login Process (if authentication required)
           Check `memory-bank/techContext.md [AUTH]` for project-specific method.

           **General login flow:**
           1. Navigate to login page (URL from techContext)
           2. Take snapshot to see login UI elements
           3. Authenticate using project-specific method:
              - Username/password form
              - OAuth buttons (Google, etc.)
              - Other (see techContext)
           4. Verify redirect to authenticated area

           **If login fails:**
           - Take screenshot of error
           - Ask user: "Login failed. Can you complete it manually? Say 'done' when ready."
   ```

2. **Linee 103-108** - Rules (rimuovere assunzione specifica)
   ```
   PRIMA:  ## Rules
           - Login is just a click on avatar - browser maintains Google session
           - Take snapshot BEFORE and AFTER each major action
   DOPO:   ## Rules
           - Auth method is project-specific - check techContext.md [AUTH]
           - Take snapshot BEFORE and AFTER each major action
   ```

---

### FASE 4: Generalizzare comandi test (j-deploy, j-close, j-bug)

**File:** `.claude/commands/j-deploy.md`

**Modifiche:**

1. **Linee 25-29** - Run Tests
   ```
   PRIMA:  ### 2. Run Tests
           ```bash
           cd src/backend && dotnet test
           ```
           - If tests fail → FIX before deploying, DO NOT proceed
   DOPO:   ### 2. Run Tests
           Run test command from `techContext.md [COMMANDS] @test`:
           - If backend: run backend tests
           - If frontend: run frontend tests (if automated)
           - If tests fail → FIX before deploying, DO NOT proceed
   ```

---

**File:** `.claude/commands/j-close.md`

**Modifiche:**

1. **Linee 21-25** - Final Tests
   ```
   PRIMA:  ### 3. Final Tests
           - If backend modified: `cd src/backend && dotnet test`
           - If frontend modified: test with ChromeDevTools locally
           - **Update notes.md:** mark "Tested" checkbox
           - If tests fail → FIX before proceeding
   DOPO:   ### 3. Final Tests
           - If backend modified: run tests (see `techContext.md [COMMANDS] @test`)
           - If frontend modified: test with ChromeDevTools locally
           - **Update notes.md:** mark "Tested" checkbox
           - If tests fail → FIX before proceeding
   ```

---

**File:** `.claude/commands/j-bug.md`

**Modifiche:**

1. **Linee 108-113** - Backend fix
   ```
   PRIMA:  **If Backend bug:**
           - Simple fix (1-2 files) → fix directly
           - Complex fix → create mini TDDAB plan in bug-notes.md
           - Run `cd src/backend && dotnet test` after fix
           - **ZERO warnings** - fix any warnings introduced
   DOPO:   **If Backend bug:**
           - Simple fix (1-2 files) → fix directly
           - Complex fix → create mini TDDAB plan in bug-notes.md
           - Run tests after fix (see `techContext.md [COMMANDS] @test`)
           - **ZERO warnings** - fix any warnings introduced
   ```

2. **Linee 124-126** - Verify section
   ```
   PRIMA:  - Backend: `cd src/backend && dotnet test` - ALL must pass
   DOPO:   - Backend: run tests (see techContext.md) - ALL must pass
   ```

---

### FASE 5: Ridurre model assignments

**File:** `.claude/commands/j-new-feature.md`

**Modifica frontmatter:**
```yaml
PRIMA:  model: opus
DOPO:   model: sonnet
```
**Razionale:** Creare branch/folder è operazione semplice, non richiede opus.

---

**File:** `.claude/commands/j-poc.md`

**Modifica frontmatter:**
```yaml
PRIMA:  model: opus
DOPO:   model: sonnet
```
**Razionale:** POC è esplorativo, sonnet è sufficiente.

---

### FASE 6: Aggiungere tracking stato per j-poc

**File:** `.claude/commands/j-poc.md`

**Aggiungere dopo Step 2 (Create POC Folder):**
```markdown
### 2b. Update MB (optional tracking)
If you want to track POC in Memory Bank:
```
@state::POC
@poc::poc-NN-description
```
Note: POC state is optional since POCs don't follow the full workflow.
Most POCs are short explorations that don't need state tracking.
```

**File:** `.claude/commands/mind-sets/junior.md`

**Aggiornare workflow diagram** per chiarire che POC è opzionale/stateless:
```mermaid
POC([POC<br>experiment only<br>no state tracking])
```

---

### FASE 7: Standardizzare path notation

**Convenzione scelta:** Path relativi SENZA `/` iniziale

**File da modificare e pattern:**

| File | Cambiare | In |
|------|----------|-----|
| j-new-feature.md | `/tasks/` | `tasks/` |
| j-new-feature.md | `/tasks/NN-feature-name/` | `tasks/NN-feature-name/` |
| j-bug.md | `/tasks/` | `tasks/` |
| j-continue.md | `/tasks/NN-feature-name/` | `tasks/NN-feature-name/` |
| j-develop.md | `/tasks/{feature}/` | `tasks/{feature}/` |
| j-e2e-generate.md | `/tasks/` | `tasks/` |
| j-review-plan.md | `/tasks/NN-*/` | `tasks/NN-*/` |
| j-deploy.md | `/tools/DEPLOY.md` | `tools/DEPLOY.md` |
| j-close.md | `/tools/DEPLOY.md` | `tools/DEPLOY.md` |
| junior.md | `/memory-bank/` | `memory-bank/` |

**Eccezione:** Mantenere `/memory-bank/` nei Prerequisites perché è un percorso standard del submodule.

---

## Ordine di Esecuzione

```
1. FASE 1: junior.md (mindset) - base per tutto
2. FASE 4: j-deploy, j-close, j-bug - comandi critici
3. FASE 2: j-e2e-generate - template E2E
4. FASE 3: j-e2e - test E2E
5. FASE 5: model assignments
6. FASE 6: POC state tracking
7. FASE 7: path notation (tutti i file)
```

---

## Checklist Finale

Dopo tutte le modifiche, verificare:

- [ ] Nessun riferimento a "Sviluppo", "Hetzner", "Telegram", "5433"
- [ ] Nessun `dotnet test` hardcodato (tutti riferiscono a techContext)
- [ ] Nessun numero task hardcodato (003, etc.)
- [ ] Nessuna sezione specifica (Calendar, Proposals, etc.)
- [ ] Tutti i path usano notation relativa (senza `/` iniziale)
- [ ] j-new-feature e j-poc usano model: sonnet
- [ ] junior.md non ha note project-specific
- [ ] Tutti i comandi riferiscono a techContext.md per valori dinamici

---

## Stima Effort

| Fase | File | Modifiche | Complessità |
|------|------|-----------|-------------|
| 1 | 1 | ~8 sezioni | Media |
| 2 | 1 | ~4 sezioni | Bassa |
| 3 | 1 | ~2 sezioni | Bassa |
| 4 | 3 | ~4 sezioni | Bassa |
| 5 | 2 | 2 linee | Triviale |
| 6 | 2 | ~2 sezioni | Bassa |
| 7 | 10 | ~15 path | Bassa |

**Totale:** ~20 file touches, ~35 modifiche puntuali

---

## Note Implementazione

1. **Usare Edit tool** per modifiche puntuali (non riscrivere file interi)
2. **Testare dopo ogni fase** che il comando sia ancora parsabile
3. **Commit dopo ogni fase** per rollback facile
4. **NON toccare** la struttura generale dei comandi - solo contenuto specifico
