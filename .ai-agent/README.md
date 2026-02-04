# AI Agent v2.1.0

Drop-in AI agent configuration for any project. Add as git submodule, run setup, done.

## Quick Start

```bash
# 1. Add as submodule
git submodule add https://github.com/LadislavSopko/ai-agent.git .ai-agent

# 2. Run setup
cd .ai-agent && ./setup.sh   # Unix
cd .ai-agent; .\setup.ps1    # Windows

# 3. Done - AI agent enabled
```

## What It Does

The setup script:
- Creates `.claude` symlink → `.ai-agent/.claude`
- Copies `CLAUDE.md`, `.mcp.json`, `memory-bank/` to project root
- Adds `.claude` to `.gitignore`

## Structure After Setup

```
your-project/
├── .ai-agent/           ← submodule (this repo)
├── .claude/             ← symlink → .ai-agent/.claude
├── .gitignore           ← contains .claude
├── .mcp.json            ← MCP config (edit for your needs)
├── CLAUDE.md            ← project instructions
└── memory-bank/
    └── README.md        ← MBEL grammar (Claude creates rest)
```

## What's Included

### Agents (`.claude/agents/`)
- `build-agent` - C# build with context compression
- `test-agent` - C# test with context compression
- `mb-reader` / `mb-writer` - Memory Bank management
- `start-planning` - TDDAB guided planning

### Mindsets (`.claude/commands/`)
- `x-csharp`, `x-typescript`, `x-java` - Language-specific
- `x-*-tddab`, `x-*-bdd` - Methodology overlays
- `y-*` variants - Agent-optimized (use build/test agents)

## Memory Bank

Claude creates Memory Bank files on first `mb` trigger:
- `productContext.md` - Project vision/goals
- `systemPatterns.md` - Architecture/patterns
- `techContext.md` - Tech stack/commands
- `activeContext.md` - Current focus
- `progress.md` - Status tracking

## Team Workflow

```bash
# Clone with submodules
git clone --recurse-submodules <your-project>

# Run setup (once per clone)
cd .ai-agent && ./setup.sh

# Update submodule
git submodule update --remote .ai-agent
```

## Testing

```bash
cd test && ./run-test.sh
```

Runs full E2E test: submodule → setup → verify → Claude CLI → MB creation.

## Requirements

- Git (submodules)
- Claude Code CLI
- For C# agents: Visual Studio + VS-MCP
