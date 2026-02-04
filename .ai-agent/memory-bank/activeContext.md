§MBEL:5.0

# Active Context

## Current Focus
@focus::JuniorDeployBackupRestore+Audit✓
@status::COMPLETED{2026-02-01}

## What Was Done

### Deploy Backup/Restore Feature
>feature::BackupRestoreDeploy{j-deploy,j-close,j-setup}✓
@purpose::SaferDeploy{backup→deploy→restore,noGitManipulation}

### New j-settings.md Fields
>added::@backup-script{optional,runsBeforeDeploy}
>added::@restore-script{optional,offeredOnDeployFail}

### Files Modified (Feature)
- memory-bank/systemPatterns.md::+Contract{@backup-script,@restore-script}
- j-deploy.md::Rewritten{backup→deploy→restore}
- j-close.md::+Step2{ReviewChanges}+Step8a-8e{backupFlow}
- j-setup.md::+Detection+Findings+Template+Validate

### Junior Commands Audit
>audit::All16Commands+Mindset{2rounds}✓
@issues::Found4{j-help:+j-debug,junior.md:+backup,e2e:paths}
@fixed::4fixes

### Audit Fixes Applied
- j-help.md::+j-debug{inCommandList}
- junior.md::+backup/restore{inDEPLOYsection}
- j-e2e-generate.md::Fixed{@test-e2e}path
- j-e2e.md::Fixed{@test-e2e}path

## Commits
- 411867d::feat(junior):add-backup/restore-to-deploy-workflow
- 6386c54::fix(junior):audit-fixes

## Next Steps
∅Ready::ForPush
