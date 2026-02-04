# AI Agent Subrepo Setup - Discussion

## Status: Draft

## Vision
Make any repository "AI agent enabled" by adding this subrepo.

## Core Concept
This project is a skeleton/template for AI agent metafiles that can be added as a subrepo to any new project.

## Structure

### What gets symlinked
- `.claude/` directory → symlinked from subrepo to project root

### What gets copied
- `src/` content → copied to project root (not symlinked)

## Integration Method: Git Submodule

This subrepo is added as a **git submodule** to host projects:
```
host-repo/
├── .ai-agent/          ← submodule (this repo)
│   ├── .claude/
│   ├── src/
│   ├── setup.sh
│   └── setup.ps1
├── .claude → .ai-agent/.claude  ← symlink (created by setup)
└── .gitignore          ← contains .claude entry
```

Works with any project type (C#, Java, Python, etc.) - no package manager dependency.

### Team workflow:
1. `git clone --recurse-submodules <host-repo>`
2. Run setup script (once after clone)
3. Done - AI agent enabled

## Setup Automation

Scripts in subrepo root:
- `setup.sh` - for Linux/macOS
- `setup.ps1` - for Windows PowerShell

### Script responsibilities:
1. **Detect OS** and use appropriate symlink command
   - Windows: `mklink /D`
   - Unix: `ln -s`
2. **Create symlink**: `.claude` → `.ai-agent/.claude`
3. **Copy contents** of `src/` to project root
4. **Guarantee `.gitignore` handling** (REQUIRED):
   - Create `.gitignore` if it doesn't exist
   - Check if `.claude` entry already exists
   - Add `.claude` entry if missing
5. Handle conflicts or existing files gracefully

## Dogfooding
This meta-project itself uses the same structure - the `.claude` directory is shared, proving the approach works.

## Open Questions
- How to handle updates when subrepo is updated?
- Should `src/` content merge or overwrite?
- Version tracking for the subrepo?

---

## Discussion Notes

### Analysis: Commands & Agents Review (2024-12-21)

#### Current Structure
```
.claude/
├── agents/
│   ├── build-agent.md      # C# build with context compression
│   ├── test-agent.md       # C# test with context compression
│   ├── mb-reader.md        # Memory Bank reader (MBEL)
│   ├── mb-writer.md        # Memory Bank writer (MBEL)
│   └── start-planning.md   # TDDAB guided planning
├── commands/
│   ├── mind-sets/          # Reusable mindset definitions
│   │   ├── csharp-senior.md
│   │   ├── y-csharp-senior.md    # Agent-optimized version
│   │   ├── tddab-planner.md
│   │   ├── y-tddab-planner.md    # Agent-optimized version
│   │   ├── bdd-developer.md
│   │   ├── y-bdd-developer.md    # Agent-optimized version
│   │   ├── typescript-senior.md
│   │   ├── java-senior.md
│   │   └── ... (overlays for npm, nx, tddab)
│   ├── x-*.md              # Standard commands (compose mindsets)
│   └── y-*.md              # Agent-optimized commands
└── settings.local.json     # Empty (just schema)
```

#### Identified Issues

**1. HARDCODED PROJECT PATHS/NAMES**
- `build-agent.md` and `test-agent.md` reference specific project names:
  - `Treu.Ogsm.sln`, `Treu.Ogsm.Core`, `LeoXfer`
  - `DfpDbContext`, `DfpIntegrationTestCollectionFixture`
- **Problem**: These are project-specific, not generic templates
- **Fix needed**: Replace with placeholders or make context-aware

**2. C#-SPECIFIC AGENTS, NO OTHERS**
- `build-agent.md` and `test-agent.md` are C#/VS-MCP only
- No equivalent agents for:
  - TypeScript (npm/nx build/test)
  - Java (Maven/Gradle build/test)
- **Recommendation**: Either make generic or create language-specific variants

**3. VS-MCP DEPENDENCY**
- C# mindsets require `mcp__vs-mcp__*` tools
- These only work with Visual Studio MCP server
- **Question**: Should non-VS environments have fallback?

**4. MBEL VERSION ASSUMPTION**
- All MB files assume MBEL v5.0
- Memory Bank structure is defined in `memory-bank/README.md`
- **OK for now**: Consistent across all files

**5. ALLOWED-TOOLS LISTS**
- All commands have massive `allowed-tools` lists (50+ tools)
- Duplicated across many files
- **Suggestion**: Consider a shared include mechanism or just list essential tools

**6. MINDSET COMPOSITION PATTERN**
- `x-*.md` commands read and compose mindsets from `mind-sets/`
- `y-*.md` are "agent-optimized" versions
- Pattern is good but naming (`x-` vs `y-`) is not self-explanatory
- **Suggestion**: Consider renaming to `std-*` and `opt-*` or similar

**7. MISSING MEMORY BANK CORE FILES**
- `memory-bank/README.md` exists (defines MBEL grammar)
- But no actual MB content files exist yet for THIS project:
  - No `productContext.md`
  - No `systemPatterns.md`
  - No `techContext.md`
  - No `activeContext.md`
  - No `progress.md`

#### Resolved Issues (2024-12-21)

1. ✅ **Parameterized C# examples**
   - Agents now use `[ProjectName]`, `[YourProject]`, `[YourSolution]` placeholders
   - No hardcoded project names

2. ✅ **VS-MCP dependency - INTENTIONAL**
   - C# development exclusively uses Visual Studio + VS-MCP
   - No fallback needed - this is by design
   - TypeScript/Java use Bash (no specialized agents needed)

3. ✅ **Command naming clarified**
   - `x-{lang}` = Standard mindset, NO agent usage
   - `y-{lang}` = Agent-optimized, WITH agent usage (build-agent, test-agent)

#### Remaining Tasks

1. **Create setup scripts** (HIGH priority)
   - `setup.sh` for Unix
   - `setup.ps1` for Windows

2. ✅ **src/ content defined**
   - `CLAUDE.md` - project instructions template
   - `.mcp.json` - MCP server configuration template
   - `memory-bank/README.md` - MBEL grammar only (AI creates other MB files)

3. **Language-specific agents** (LOW priority, optional)
   - TypeScript/Java agents only if needed

---

## Testing Strategy (2024-12-21)

### Test Directory Structure
```
ai-agent/
├── test/
│   ├── fake-project/        ← simulates host repo (gitignored)
│   ├── run-test.sh          ← Unix test runner
│   ├── run-test.ps1         ← Windows test runner
│   └── README.md            ← how to run tests
```

### Test Flow
1. **SETUP** - Clean and create fake-project/, git init
2. **SIMULATE** - Create .ai-agent/ symlink → parent repo
3. **RUN** - Execute setup.sh or setup.ps1
4. **VERIFY**:
   - `.claude` symlink exists and points correctly
   - `.gitignore` contains `.claude` entry
   - No duplicate entries on re-run (idempotent)
   - `src/` files copied (when defined)
5. **REPORT** - PASS/FAIL with details

### Testing from WSL
Can test both scripts:
- `./run-test.sh` → tests Unix setup
- `powershell.exe ./run-test.ps1` → tests Windows setup

