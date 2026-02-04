§MBEL:5.0

# System Patterns

## Architecture
@pattern::SubrepoTemplate
```
host-repo/
├── .ai-agent/          ← gitSubmodule{thisRepo}
│   ├── .claude/        ← agentConfig
│   ├── src/            ← templateFiles
│   ├── memory-bank/    ← MBELdocs
│   ├── setup.sh        ← unixSetup
│   └── setup.ps1       ← windowsSetup
├── .claude → .ai-agent/.claude  ← symlink
└── .gitignore          ← includes:.claude
```

## Component Structure

### .claude/ Directory
@components::
- agents/::SpecializedSubagents
  - build-agent.md::C#BuildCompression
  - test-agent.md::C#TestCompression
  - mb-reader.md::MemoryBankReader
  - mb-writer.md::MemoryBankWriter
  - start-planning.md::TDDABGuidedPlanning

- commands/::UserInvocableSkills
  - mind-sets/::ReusableMindsets{base+overlays+wsl+junior}
  - tasks-cvm/::CVMDocumentation{guides+paradigm}
  - x-*.md::StandardCommands{compose:mindsets}
  - x-cvm-*.md::CVMTools{dryrun,generate,learn}
  - y-*.md::AgentOptimized{context:efficient}
  - j-*.md::JuniorWorkflow{guided:14commands}
  - w-*.md::WSLOptimized{wsl:5commands}

### Mindset Composition Pattern
@pattern::MindsetLayers
```
BaseLayer::LanguageSenior{csharp,java,typescript}
    ↓
OverlayLayer::Methodology{tddab,bdd}
    ↓
ExtensionLayer::Specialized{debug-protocol-e2e}
    ↓
OptimizationLayer::AgentFirst{y-prefix}
```

### Command Template Pattern
@pattern::CommandGeneralization
!purpose::UniversalCommands{noProjectSpecificHardcoding}
@rules::
- UsePlaceholders::{Solution}.sln,{LOG_PATH},{FRONTEND_PORT}
- x/y/w/bbc-commands→ReferenceTechContext::seeTechContext.md{forProjectValues}
- j-commands→ReferenceJSettings::seeJ-settings.md{forProjectValues}
- NoAbsolutePaths::useRelative+$HOME
- NoProjectNames::useGenericExamples

### Command Naming Convention
@naming::
- x-{lang}::StandardMindset
- x-{lang}-tddab::Standard+TDDAB
- x-{lang}-bdd::Standard+BDD
- x-analisi::AnalisiDocumentale{zeroCodice,Markdown+Mermaid}
- x-cvm-*::CVMTools{dryrun,generate,learn}
- y-{lang}::AgentOptimized
- y-{lang}-tddab::AgentOptimized+TDDAB
- j-{action}::JuniorWorkflow{bug,develop,save,status,etc}
- w-{lang}::WSLOptimized{csharp,typescript,bdd}
- bbc-{action}::BlackBoxComposition{analyze,work,debug,integrate,refactor}
- tasks-cvm/*::CVMDocumentation{guides}

### Junior Workflow Commands
@pattern::JuniorWorkflow
```
j-setup::ConfigureProjectSettings{creates:j-settings.md}!
j-help::ShowAvailableCommands
j-new-feature::StartNewFeature
j-bug::FixBug
j-debug::UniversalDebug{ProtocolD,FE|FE→BE|BE}
j-poc::ProofOfConcept
j-develop::GuidedDevelopment
j-continue::ContinueWork
j-save::SaveProgress
j-status::ShowStatus
j-review-plan::ReviewPlan
j-e2e::RunE2ETests
j-e2e-generate::GenerateE2ETests
j-test-browser::BrowserTesting
j-deploy::DeployApplication
j-close::CloseTask
```

### Junior Settings Pattern
@pattern::JuniorSettings
!purpose::ProjectSpecificConfiguration{noHardcoding}
@file::j-settings.md{projectRoot}
@createdBy::j-setup{interactive}
@contract::
```
[Project]
@project-name, @project-type, @language

[Folders]
@code, @backend, @frontend, @tasks, @docs, @tools

[Commands]
@test-backend, @test-frontend, @build
@start-backend, @start-frontend
@migrations-add, @migrations-apply

[Ports]
@frontend-port, @backend-port, @db-port

[Git]
@main-branch, @dev-branch

[Deploy]
@deploy-script, @deploy-docs, @domain
@backup-script, @restore-script

[Auth]
@auth-method, @auth-notes

[Database]
@db-type, @db-local

[Methodology]
@backend-method, @frontend-method, @tddab-file

[Limitations]
@limitations
```
@workflow::
1. j-setup{firstTime}→InteractiveConfig→CreateFile
2. j-setup{exists}→ValidateSettings→AllowChanges
3. AllJ*Commands→ReadSettings→UseValues

### WSL Mindsets
@pattern::WSLMindsets
- wsl-csharp-senior::C#ForWSL
- wsl-typescript-senior::TSForWSL
- wsl-bdd-developer::BDDForWSL
- wsl-tddab-planner::TDDABForWSL
- junior::GuidedDevelopment

### Debug Mindsets
@pattern::DebugMindsets
- debug-protocol::Base{RIDHV,anyLanguage}
- debug-protocol-e2e::Extension{multiLayer,$include:base}

### Analisi Mindsets
@pattern::AnalisiMindsets
- analisi-documentale::SeniorBusinessAnalyst{zeroCodice,Markdown+Mermaid}

## Integration Patterns

### Git Submodule Flow
@flow::Integration
1. git submodule add {repo} .ai-agent
2. run setup.sh|setup.ps1
3. symlink created + .gitignore updated
4. AI agent ready

### Setup Script Pattern
@pattern::SetupScript
- DetectOS::Windows|Unix
- CreateSymlink::.claude→.ai-agent/.claude
- CopySrc::src/*→projectRoot
- UpdateGitignore::Guarantee{.claude,.cvm entries}
- SymlinkMBReadme::memory-bank/README.md→submodule{grammarCentralized}
  ↳PathPrefix::../memory-bank/README.md{resolveFromProjectRoot}
  ↳VerifyResolves::Test{checkSymlinkTarget}
- CreateMBArchive::memory-bank/archive/{forDailyHistory}

## BBC Pattern (Black Box Composition)
@pattern::BBC
!purpose::AIAgentEffectiveness{largeCodebases}
@problem::ContextWindowLimitation→AgentGetsLost
@solution::DecomposeIntoBlackBoxes{5-20files,testableAlone}

### BBC Commands
```
bbc-analyze::ProjectDecomposition{opus}→BBC-MAP.md
bbc-review::AuditBBCMap{opus}→FindIssues{4categories}
bbc-work::FocusedDevelopment{sonnet}→OneBBOnly
bbc-plan::TDDABPlanning{opus}→ComprehensiveTests{~100%}
bbc-e2e::E2ETesting{opus}→TestAllBBsTogether{noMocks}
bbc-debug::SystematicDebugging{opus}→IsolateBreakage
bbc-integrate::ComposeBBs{opus}→VerifyWiring
bbc-refactor::SafeRefactoring{opus}→KeepInterface
```

### BBC Prerequisites Order
@pattern::BBCPrerequisites
```
1. Read (if not already done) MB skip all subdirs
2. Read: `.claude/commands/mind-sets/{mindset}.md`
3. Project files (BBC-MAP.md, bb-definitions/)
4. User input (BB name, issue, etc.)
```

### BBC Mindsets
```
bbc-architect::ThinkResponsibilities¬Files
bbc-developer::ScopeDisicpline{oneBBonly}
bbc-detective::TestIsolate{leavesFirst}
bbc-introduction::CoreConcepts
bbc-tddab-planner::BBC+TDDAB{fakesWithBehavior,namespacePreservation}
```

### BBC Artifacts
```
tasks/bbc/{project}/
├─ BBC-MAP.md          ← masterDecomposition
├─ bb-definitions/     ← perBBdetails
└─ diagrams/           ← mermaidFlows
```

@principles::
- VerticalSlicing::BBsCutAcrossLayers
- InterfacesSacred::BreakingBreaksOthers
- ScopeDiscipline::OnlyBBFiles
- TestInIsolation::MockDependencies
- DiagramFirst::HumanValidatesVisually
- WrapperPattern::BB-W{N}ForProtocolAdapters

### BB Wrapper Pattern
@pattern::BBWrapper
- Purpose::ExposeAnotherBBViaDifferentProtocol
- Naming::BB-W{N}{wrapsCoreBB}
- Characteristics::Thin{<500LOC}+NoBusinessLogic+TotalDependency
- Types::HTTPController+gRPCService+MCPBridge+CLICommand
- Testing::IntegrationTests{notUnit}
- Visual::DashedBox+DashedArrow{-.->}

## Debug Protocol Pattern
@pattern::ProtocolD
!purpose::SystematicDebugging{evidenceBased,noGuessing}
@methodology::RIDHV
```
1. READ    → QuoteExactError{fromLogs,notParaphrased}
2. ISOLATE → FindPreciseLocation{file:line,notArea}
3. DOCS    → CheckFrameworkDocs{ifRelevant}
4. HYPOTHESIZE → StatePrediction{whatWillChange}
5. VERIFY  → OneChangeOnly{testPrediction}
```

### Debug Mindsets
```
debug-protocol.md    ← Base{universalDebugging,anyLanguage}
debug-protocol-e2e.md ← Extension{multiLayer:frontend+backend+DB}
```

### Integration Points
@integrates::
- bbc-debug::UsesProtocolD{forBBCDebugging}
- j-bug::UsesProtocolD{forJuniorBugFixing}
- j-debug::UsesProtocolD{universalDebugging,anyLayer}
- i-test-be::UsesProtocolD{forBackendTesting}
- i-test-e2e::UsesProtocolD{forE2ETesting}

@principles::
- LogsFirst::AlwaysFindLogFileBeforeDebug
- NeverGuess::EvidenceFromLogsRequired
- OneChange::SingleModificationPerCycle
- PredictionRequired::StateExpectedOutcome

## Memory Bank Pattern
@pattern::MBEL
- Version::§MBEL:5.0
- Files::productContext,systemPatterns,techContext,activeContext,progress,history
- Compression::%75{target}
- ReadOrder::product→system→tech→active→progress{¬history}

### MB Lifecycle Pattern
@pattern::MBLifecycle
```
activeContext.md → CurrentTaskOnly{overwrite¬append}
progress.md → TaskProgress{clearsOnNewTask}
history.md → CompletedBuffer{writeOnly,¬read}
archive/YYYY-MM-DD.md → DailyArchive{fromHistory}
```
@rules::
- activeContext::Overwrite{notAppend}→Completed→history
- progress::ClearOnNewTask→ParallelTasks=Sections
- history::WriteOnly{dailyArchive}→archive/YYYY-MM-DD.md

## Analisi Documentale Pattern
@pattern::AnalisiDocumentale
!purpose::SeniorBusinessAnalyst{zeroCodice}
@output::DocumentazioneOnly{Markdown+Mermaid}
@language::
- Programmers::English{architecture,specs,patterns}
- Stakeholders::Italian{summary,decisions,risks}
@workflow::
```
tasks/WIP-*.md → Discussione{bozze,ragionamenti}
    ↓
analisi/*.md → Deliverables{professionale,versionato}
```
@rules::
- ZeroCodice::NeverWriteCode
- DiagramFirst::Mermaid>Text{10x}
- technologie.md::SingleSourceForVersions{¬inDeliverables}
