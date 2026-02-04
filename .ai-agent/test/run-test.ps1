# Test runner for AI Agent setup (Windows PowerShell)
# Uses REAL git submodule to test actual flow
# Usage: .\run-test.ps1 [-E2E]

param(
    [switch]$E2E
)

$ErrorActionPreference = "Stop"

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RepoRoot = Split-Path -Parent $ScriptDir
$FakeProject = Join-Path $ScriptDir "fake-project"
$SubrepoName = ".ai-agent"

Write-Host "=== AI Agent Setup Test ===" -ForegroundColor Cyan
Write-Host "Repo root: $RepoRoot"
Write-Host "Fake project: $FakeProject"
Write-Host ""

# 1. Clean everything
Write-Host "=== Step 1: Clean fake-project ===" -ForegroundColor Cyan
if (Test-Path $FakeProject) {
    Remove-Item -Path $FakeProject -Recurse -Force
}
New-Item -ItemType Directory -Path $FakeProject -Force | Out-Null
Write-Host "[OK] Cleaned" -ForegroundColor Green

# 2. Initialize as git repo
Write-Host ""
Write-Host "=== Step 2: Init git repo ===" -ForegroundColor Cyan
Push-Location $FakeProject
git init -q
git config user.email "test@test.com"
git config user.name "Test"
# Need initial commit for submodule to work
"# Fake Project" | Out-File -FilePath "README.md" -Encoding utf8
git add README.md
git commit -q -m "Initial commit"
Write-Host "[OK] Git initialized with initial commit" -ForegroundColor Green

# 3. Add ai-agent as REAL git submodule
Write-Host ""
Write-Host "=== Step 3: Add git submodule ===" -ForegroundColor Cyan
# Enable file protocol for local submodule (git security)
git config --global protocol.file.allow always
git submodule add -q $RepoRoot $SubrepoName
git commit -q -m "Add ai-agent submodule"
Write-Host "[OK] Added $SubrepoName as git submodule" -ForegroundColor Green

# 4. Run setup script
Write-Host ""
Write-Host "=== Step 4: Run setup.ps1 ===" -ForegroundColor Cyan
$SubrepoPath = Join-Path $FakeProject $SubrepoName
Push-Location $SubrepoPath
& ./setup.ps1
Pop-Location

# 5. Verify results
Write-Host ""
Write-Host "=== Step 5: Verify ===" -ForegroundColor Cyan
$Pass = $true

# Check .claude symlink
$ClaudeLink = Join-Path $FakeProject ".claude"
if (Test-Path $ClaudeLink) {
    $item = Get-Item $ClaudeLink -Force
    if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
        Write-Host "[PASS] .claude symlink exists" -ForegroundColor Green
    } else {
        Write-Host "[FAIL] .claude exists but not a symlink" -ForegroundColor Red
        $Pass = $false
    }
} else {
    Write-Host "[FAIL] .claude symlink missing" -ForegroundColor Red
    $Pass = $false
}

# Check .gitignore for .claude
$Gitignore = Join-Path $FakeProject ".gitignore"
if (Test-Path $Gitignore) {
    $content = Get-Content $Gitignore -Raw
    if ($content -match "(?m)^\.claude\r?$") {
        Write-Host "[PASS] .gitignore contains .claude" -ForegroundColor Green
    } else {
        Write-Host "[FAIL] .gitignore missing .claude entry" -ForegroundColor Red
        $Pass = $false
    }
    # Check .gitignore for .cvm
    if ($content -match "(?m)^\.cvm\r?$") {
        Write-Host "[PASS] .gitignore contains .cvm" -ForegroundColor Green
    } else {
        Write-Host "[FAIL] .gitignore missing .cvm entry" -ForegroundColor Red
        $Pass = $false
    }
} else {
    Write-Host "[FAIL] .gitignore missing" -ForegroundColor Red
    $Pass = $false
}

# Check src files copied
$ClaudeMd = Join-Path $FakeProject "CLAUDE.md"
if (Test-Path $ClaudeMd) {
    Write-Host "[PASS] CLAUDE.md copied" -ForegroundColor Green
} else {
    Write-Host "[FAIL] CLAUDE.md not copied" -ForegroundColor Red
    $Pass = $false
}

$MemoryBank = Join-Path $FakeProject "memory-bank"
if (Test-Path $MemoryBank) {
    Write-Host "[PASS] memory-bank/ copied" -ForegroundColor Green
} else {
    Write-Host "[FAIL] memory-bank/ not copied" -ForegroundColor Red
    $Pass = $false
}

# Check memory-bank/README.md is symlink
$MBReadme = Join-Path $MemoryBank "README.md"
if (Test-Path $MBReadme) {
    $item = Get-Item $MBReadme -Force
    if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
        Write-Host "[PASS] memory-bank/README.md is symlink" -ForegroundColor Green
    } else {
        Write-Host "[FAIL] memory-bank/README.md is not a symlink" -ForegroundColor Red
        $Pass = $false
    }
} else {
    Write-Host "[FAIL] memory-bank/README.md missing" -ForegroundColor Red
    $Pass = $false
}

# Check memory-bank/archive exists
$MBArchive = Join-Path $MemoryBank "archive"
if (Test-Path $MBArchive) {
    Write-Host "[PASS] memory-bank/archive/ exists" -ForegroundColor Green
} else {
    Write-Host "[FAIL] memory-bank/archive/ missing" -ForegroundColor Red
    $Pass = $false
}

# Check submodule is real
$GitModules = Join-Path $FakeProject ".gitmodules"
if (Test-Path $GitModules) {
    Write-Host "[PASS] .gitmodules exists (real submodule)" -ForegroundColor Green
} else {
    Write-Host "[FAIL] .gitmodules missing" -ForegroundColor Red
    $Pass = $false
}

# Check .mcp.json copied
$McpJson = Join-Path $FakeProject ".mcp.json"
if (Test-Path $McpJson) {
    Write-Host "[PASS] .mcp.json copied" -ForegroundColor Green
} else {
    Write-Host "[FAIL] .mcp.json not copied" -ForegroundColor Red
    $Pass = $false
}

Pop-Location

# Final result
Write-Host ""
if ($Pass) {
    Write-Host "=== SETUP TEST PASSED ===" -ForegroundColor Green

    if ($E2E) {
        Write-Host ""

        # 6. Run Claude CLI to create Memory Bank
        Write-Host "=== Step 6: Run Claude CLI ===" -ForegroundColor Cyan
        Push-Location $FakeProject
        claude --print --dangerously-skip-permissions "read mb and create all memory bank files for this project in MBEL format"
        Pop-Location

        # Verify MB files created
        Write-Host ""
        Write-Host "=== Step 7: Verify Memory Bank ===" -ForegroundColor Cyan
        $ProductContext = Join-Path $FakeProject "memory-bank\productContext.md"
        $ActiveContext = Join-Path $FakeProject "memory-bank\activeContext.md"
        $Progress = Join-Path $FakeProject "memory-bank\progress.md"

        if ((Test-Path $ProductContext) -and (Test-Path $ActiveContext) -and (Test-Path $Progress)) {
            Write-Host "[PASS] Memory Bank files created by Claude" -ForegroundColor Green
            Write-Host ""
            Write-Host "=== FULL E2E TEST PASSED ===" -ForegroundColor Green
        } else {
            Write-Host "[FAIL] Memory Bank files not created" -ForegroundColor Red
            exit 1
        }
    } else {
        Write-Host "(use -E2E to run Claude CLI tests)" -ForegroundColor Gray
    }
} else {
    Write-Host "=== TEST FAILED ===" -ForegroundColor Red
    exit 1
}
