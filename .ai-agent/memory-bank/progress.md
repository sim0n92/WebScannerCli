§MBEL:5.0

# Progress

## What Works
✓MBELGrammar::README.md{v5.0,immutable}
✓AgentDefinitions::5agents{build,test,mb-r,mb-w,planning}
✓MindsetLibrary::20+mindsets{C#,TS,Java,TDDAB,BDD,WSL,Junior}
✓CommandStructure::x-*,y-*,j-*,w-*{compositionPattern}
✓SetupScripts::setup.sh+setup.ps1{.claude+.cvm→gitignore,autoMigrate}
✓TestInfra::run-test.sh+run-test.ps1{realGitSubmodule+ClaudeCLI}
✓E2EValidation::BothPlatforms{Bash+PowerShell}
✓LineEndings::.gitattributes{LFenforced}
✓README::UsageInstructions
✓TestFlags::--e2e|-E2E{optionalE2E}
✓JuniorWorkflow::j-*{16commands,j-setup+guidedDev+j-debug}
✓JuniorSettings::j-settings.md{projectSpecificConfig}
✓WSLCommands::w-*{5commands,wslOptimized}
✓CVMSupport::x-cvm-*{3commands}+tasks-cvm/{2docs}
✓BBCMethod::bbc-*{5commands}+mind-sets/bbc-*{4mindsets}+tasks/bbc/{docs}
✓BBCPlan::bbc-plan{BBC→TDDAB}+bbc-tddab-planner{mindset}
✓BBCReview::bbc-review{audit:structural+interface+connection+logic}
✓BBCE2E::bbc-e2e{testAllBBsTogether,noMocks,4levels}
✓DebugProtocol::debug-protocol{base:RIDHV}+debug-protocol-e2e{extension:multiLayer}
✓CommandAudit::AllCommands{generalized,noProjectSpecifics}
✓AnalisiDocumentale::x-analisi+analisi-documentale.md{SeniorBusinessAnalyst,zeroCodice}
✓MBLifecycle::history.md+archive/{overwrite¬append,dailyArchive}
✓SetupMBSymlink::README.md→submodule{grammarCentralized,pathPrefixFixed}
✓MBReadInstructions::Standardized{"Read (if not already done) MB skip all subdirs",46files}

## Command Naming
@naming::
- x-{lang}::StandardMindset{noAgentUsage}
- x-analisi::AnalisiDocumentale{zeroCodice,Markdown+Mermaid}
- y-{lang}::AgentOptimized{withAgentUsage}
- j-{action}::JuniorWorkflow{guidedCommands,readsJ-settings.md}
- j-setup::ProjectConfiguration{createsJ-settings.md}
- w-{lang}::WSLOptimized{wslSpecific}
- bbc-{action}::BlackBoxComposition{largeCodebases}
- bbc-plan::BBC→TDDAB{comprehensiveTestPlanning}

## Recently Completed
✓JuniorDeployBackupRestore+Audit{2026-02-01}::
- Feature::BackupRestoreDeploy{4files,noGitManipulation}
- Added::@backup-script,@restore-script{j-settings.md}
- Audit::All16Commands+Mindset{4issues,4fixed}
- Fixes::j-help{+j-debug},junior.md{+backup},e2e{paths}
- Commits::411867d+6386c54

✓JuniorIntelligenceAudit{2026-01-31}::
- IntelligenceVsBlindAudit::7files{8issues,7fixed}
- FixedHigh::CommitVerification{3files},StateFlexibility{2files}
- FixedMedium::StatusRealityCheck,GoldenRule11
- Commit::cdcd1bd{v2.4.0}

✓JuniorAuditV2{2026-01-31}::
- FollowUpAudit::15commands+mindset{11issues,5fixed}
- FixedHigh::StepReference{j-bug},VariableName{junior.md}
- FixedMedium::DeployFailChoice{restore|fix},IntelligentClose
- Skipped::j-save{localCommitOK}
- Commit::47839ea{v2.3.0}

✓JuniorAudit{2025-01-31}::
- DeepAudit::15commands+mindset{20+issues}
- FixedCritical::ChromeDevToolsCheck,AutoDeploy,DeployFail
- FixedHigh::GitConflicts,ConfigurablePaths,BugFeatureTracking
- FixedMedium::ModelSelection,StateValidation,BranchConfirm
- Added::5Languages,GoldenRule10{AskUserQuestion}
- Report::tasks/junior-audit-2025-01-31.md

✓JuniorRefactor{2025-01-31}::
- CreatedJ-setup.md::InteractiveProjectConfiguration
- CreatedJ-settings.mdContract::AllProjectSpecificValues
- Updated15JuniorFiles::RemovedAllHardcoding
- UpdatedSystemPatterns::DocumentedNewPattern

## In Progress
∅None

## Blocked
∅None

## Not Started
○LanguageAgents::TS+Java{optional}

## Metrics
@files::
- Agents::#5
- Commands::#52+{x:~14,y:~10,j:15,w:5,bbc:8,i:3}
- Mindsets::#28+{base:15,wsl:4,junior:1,bbc:5,debug:2,analisi:1}
- CVMDocs::#2{tasks-cvm/}
- BBCDocs::#1{tasks/bbc/}
- MBFiles::#7{+history.md}
- SetupScripts::#2
- TestScripts::#2

@coverage::
- C#::Full{agents+mindsets+commands+wsl}
- TypeScript::Partial{mindsets+commands+wsl}
- Java::Partial{mindsets+commands}
- Junior::Full{16guidedCommands+j-settings.md+j-debug}
- WSL::Full{5commands+4mindsets}
- BBC::Full{8commands+5mindsets+docs}
- Analisi::Full{1command+1mindset}

@testCoverage::
- Bash::✓Full{10checks,--e2e:optional}
- PowerShell::✓Full{10checks,-E2E:optional}

## Design Decisions
✓VS-MCPRequired::C#
✓C#AgentsOnly::TS+Java:useBash
✓ToolListsDuplicated::Intentional
✓MBOnlyREADME::AICreatesRest
✓SrcContent::CLAUDE.md+.mcp.json+memory-bank/README.md
✓RealGitSubmodule::InTests
✓ASCIIEncoding::AvoidBOM
✓CVMIgnored::setup→.cvm{destGitignore}
✓MBLifecycle::activeContext{overwrite}+progress{clear}+history{archive}
✓MBReadmeSymlink::grammarFromSubmodule{singleSource}
✓AutoMigrate::.claude{ClaudeCodeConflict→resolved,preservesSettings}
✓JuniorSettings::j-settings.md{separateFromMB,inProjectRoot}
