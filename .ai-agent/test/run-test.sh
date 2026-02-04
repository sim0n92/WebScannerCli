#!/bin/bash
# Test runner for AI Agent setup (Unix)
# Uses REAL git submodule to test actual flow
# Usage: ./run-test.sh [--e2e]

set -e

# Parse arguments
RUN_E2E=false
for arg in "$@"; do
    case $arg in
        --e2e) RUN_E2E=true ;;
    esac
done

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(dirname "$SCRIPT_DIR")"
FAKE_PROJECT="$SCRIPT_DIR/fake-project"
SUBREPO_NAME=".ai-agent"

echo "=== AI Agent Setup Test ==="
echo "Repo root: $REPO_ROOT"
echo "Fake project: $FAKE_PROJECT"
echo ""

# 1. Clean everything
echo "=== Step 1: Clean fake-project ==="
rm -rf "$FAKE_PROJECT"
mkdir -p "$FAKE_PROJECT"
echo "[OK] Cleaned"

# 2. Initialize as git repo
echo ""
echo "=== Step 2: Init git repo ==="
cd "$FAKE_PROJECT"
git init -q
git config user.email "test@test.com"
git config user.name "Test"
git config core.autocrlf false
git config core.eol lf
# Need initial commit for submodule to work
echo "# Fake Project" > README.md
git add README.md
git commit -q -m "Initial commit"
echo "[OK] Git initialized with initial commit"

# 3. Add ai-agent as REAL git submodule
echo ""
echo "=== Step 3: Add git submodule ==="
# Enable file protocol for local submodule (git security)
git config --global protocol.file.allow always
git submodule add -q "$REPO_ROOT" "$SUBREPO_NAME"
git commit -q -m "Add ai-agent submodule"
echo "[OK] Added $SUBREPO_NAME as git submodule"

# 4. Run setup script
echo ""
echo "=== Step 4: Run setup.sh ==="
cd "$FAKE_PROJECT/$SUBREPO_NAME"
bash ./setup.sh

# 5. Verify results
echo ""
echo "=== Step 5: Verify ==="
PASS=true

# Check .claude symlink
if [ -L "$FAKE_PROJECT/.claude" ]; then
    echo "[PASS] .claude symlink exists"
else
    echo "[FAIL] .claude symlink missing"
    PASS=false
fi

# Check .gitignore for .claude
if grep -qx ".claude" "$FAKE_PROJECT/.gitignore" 2>/dev/null; then
    echo "[PASS] .gitignore contains .claude"
else
    echo "[FAIL] .gitignore missing .claude entry"
    PASS=false
fi

# Check .gitignore for .cvm
if grep -qx ".cvm" "$FAKE_PROJECT/.gitignore" 2>/dev/null; then
    echo "[PASS] .gitignore contains .cvm"
else
    echo "[FAIL] .gitignore missing .cvm entry"
    PASS=false
fi

# Check src files copied
if [ -f "$FAKE_PROJECT/CLAUDE.md" ]; then
    echo "[PASS] CLAUDE.md copied"
else
    echo "[FAIL] CLAUDE.md not copied"
    PASS=false
fi

if [ -d "$FAKE_PROJECT/memory-bank" ]; then
    echo "[PASS] memory-bank/ copied"
else
    echo "[FAIL] memory-bank/ not copied"
    PASS=false
fi

# Check memory-bank/README.md is symlink AND resolves correctly
if [ -L "$FAKE_PROJECT/memory-bank/README.md" ] && [ -e "$FAKE_PROJECT/memory-bank/README.md" ]; then
    echo "[PASS] memory-bank/README.md is symlink and resolves"
else
    if [ -L "$FAKE_PROJECT/memory-bank/README.md" ]; then
        echo "[FAIL] memory-bank/README.md is symlink but BROKEN (target not found)"
    else
        echo "[FAIL] memory-bank/README.md is not a symlink"
    fi
    PASS=false
fi

# Check memory-bank/archive exists
if [ -d "$FAKE_PROJECT/memory-bank/archive" ]; then
    echo "[PASS] memory-bank/archive/ exists"
else
    echo "[FAIL] memory-bank/archive/ missing"
    PASS=false
fi

# Check submodule is real
if [ -f "$FAKE_PROJECT/.gitmodules" ]; then
    echo "[PASS] .gitmodules exists (real submodule)"
else
    echo "[FAIL] .gitmodules missing"
    PASS=false
fi

# Check .mcp.json copied
if [ -f "$FAKE_PROJECT/.mcp.json" ]; then
    echo "[PASS] .mcp.json copied"
else
    echo "[FAIL] .mcp.json not copied"
    PASS=false
fi

# Final result
echo ""
if [ "$PASS" = true ]; then
    echo "=== SETUP TEST PASSED ==="

    if [ "$RUN_E2E" = true ]; then
        echo ""
        # 6. Run Claude CLI to create Memory Bank
        echo "=== Step 6: Run Claude CLI ==="
        cd "$FAKE_PROJECT"
        claude --print --dangerously-skip-permissions "read mb and create all memory bank files for this project in MBEL format"

        # Verify MB files created
        echo ""
        echo "=== Step 7: Verify Memory Bank ==="
        if [ -f "$FAKE_PROJECT/memory-bank/productContext.md" ] && \
           [ -f "$FAKE_PROJECT/memory-bank/activeContext.md" ] && \
           [ -f "$FAKE_PROJECT/memory-bank/progress.md" ]; then
            echo "[PASS] Memory Bank files created by Claude"
            echo ""
            echo "=== FULL E2E TEST PASSED ==="
        else
            echo "[FAIL] Memory Bank files not created"
            exit 1
        fi
    else
        echo "(use --e2e to run Claude CLI tests)"
    fi
else
    echo "=== TEST FAILED ==="
    exit 1
fi
