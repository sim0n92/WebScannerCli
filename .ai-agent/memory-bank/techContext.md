§MBEL:5.0

# Tech Context

## Stack
@stack::MetaProject{noRuntime}
- Format::Markdown{.md}
- Schema::JSON{settings}
- Scripts::Bash+PowerShell

## Dependencies
@deps::None{pureTemplate}
- Git::Required{submodules}
- ClaudeCode::Required{consumer}
- MCPServers::Optional{perLanguage}

## MCP Requirements by Language
@mcp::
- C#::vs-mcp{required}
- TypeScript::none{usesBash}
- Java::none{usesBash}

## Directory Structure
```
.
├── .claude/              ← agentMetafiles
│   ├── agents/           ← subagentDefinitions
│   ├── commands/         ← skillDefinitions
│   │   └── mind-sets/    ← reusableMindsets
│   ├── settings.local.json
│   └── .gitignore
├── memory-bank/          ← MBELdocs
│   ├── README.md         ← MBELgrammar{immutable}
│   ├── productContext.md
│   ├── systemPatterns.md
│   ├── techContext.md
│   ├── activeContext.md
│   └── progress.md
├── src/                  ← templatesToCopy
├── tasks/                ← discussionDocs
├── CLAUDE.md             ← projectInstructions
├── setup.sh              ← unixInstaller
└── setup.ps1             ← windowsInstaller
```

## Commands
@commands::
- Setup::
  - Unix::`./setup.sh`
  - Windows::`.\setup.ps1`

- Activation::
  - C#::`/x-csharp` | `/y-csharp`
  - TypeScript::`/x-typescript`
  - Java::`/x-java`
  - TDDAB::`/x-csharp-tddab` | `/y-csharp-tddab`
  - BDD::`/x-bdd` | `/y-bdd`

## File Formats
@formats::
- Agents::Markdown{frontmatter:yaml}
  - name::string
  - description::string
  - tools::commaSeparatedList
  - model::sonnet|opus|haiku
  - color::string

- Commands::Markdown{frontmatter:yaml}
  - allowed-tools::commaSeparatedList
  - description::string

## MBEL Reference
@mbel::v5.0
- Grammar::memory-bank/README.md{immutable}
- Operators::#27{core}
- Compression::%75{target}
