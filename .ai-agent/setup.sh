#!/bin/bash
# AI Agent Setup Script (Unix)
# Run from .ai-agent/ directory to set up AI agent in parent project

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
SUBREPO_NAME="$(basename "$SCRIPT_DIR")"
PROJECT_ROOT="$(dirname "$SCRIPT_DIR")"

echo "=== AI Agent Setup ==="
echo "Subrepo: $SCRIPT_DIR"
echo "Project: $PROJECT_ROOT"
echo ""

# 1. Create .claude symlink
CLAUDE_LINK="$PROJECT_ROOT/.claude"
CLAUDE_TARGET="$SUBREPO_NAME/.claude"

if [ -L "$CLAUDE_LINK" ]; then
    echo "[OK] .claude symlink already exists"
elif [ -d "$CLAUDE_LINK" ]; then
    # Auto-migrate: Claude Code creates .claude/ automatically, we need to replace it
    echo "[MIGRATE] .claude directory found (created by Claude Code)"

    # Backup user settings if they exist
    SETTINGS_BACKUP=""
    if [ -f "$CLAUDE_LINK/settings.local.json" ]; then
        SETTINGS_BACKUP=$(mktemp)
        cp "$CLAUDE_LINK/settings.local.json" "$SETTINGS_BACKUP"
        echo "[BACKUP] settings.local.json saved"
    fi

    # Remove the directory
    rm -rf "$CLAUDE_LINK"
    echo "[REMOVE] .claude directory removed"

    # Create symlink
    ln -s "$CLAUDE_TARGET" "$CLAUDE_LINK"
    echo "[CREATE] .claude -> $CLAUDE_TARGET"

    # Restore user settings
    if [ -n "$SETTINGS_BACKUP" ] && [ -f "$SETTINGS_BACKUP" ]; then
        cp "$SETTINGS_BACKUP" "$CLAUDE_LINK/settings.local.json"
        rm "$SETTINGS_BACKUP"
        echo "[RESTORE] settings.local.json restored"
    fi
elif [ -e "$CLAUDE_LINK" ]; then
    echo "[ERROR] .claude exists but is not a symlink or directory"
    exit 1
else
    echo "[CREATE] .claude -> $CLAUDE_TARGET"
    ln -s "$CLAUDE_TARGET" "$CLAUDE_LINK"
fi

# 2. Copy src/ contents to project root (including dotfiles)
if [ -d "$SCRIPT_DIR/src" ]; then
    echo ""
    echo "=== Copying src/ contents ==="
    shopt -s dotglob
    for item in "$SCRIPT_DIR/src"/*; do
        if [ -e "$item" ]; then
            name="$(basename "$item")"
            dest="$PROJECT_ROOT/$name"
            if [ -e "$dest" ]; then
                echo "[SKIP] $name already exists"
            else
                echo "[COPY] $name"
                cp -r "$item" "$dest"
            fi
        fi
    done
    shopt -u dotglob
fi

# 3. Ensure .gitignore has .claude entry
GITIGNORE="$PROJECT_ROOT/.gitignore"
echo ""
echo "=== Updating .gitignore ==="

if [ ! -f "$GITIGNORE" ]; then
    echo "[CREATE] .gitignore"
    printf ".claude\n.cvm\n" > "$GITIGNORE"
else
    if grep -qx ".claude" "$GITIGNORE" 2>/dev/null; then
        echo "[OK] .claude already in .gitignore"
    else
        echo "[ADD] .claude to .gitignore"
        echo ".claude" >> "$GITIGNORE"
    fi
    if grep -qx ".cvm" "$GITIGNORE" 2>/dev/null; then
        echo "[OK] .cvm already in .gitignore"
    else
        echo "[ADD] .cvm to .gitignore"
        echo ".cvm" >> "$GITIGNORE"
    fi
fi

# 4. Symlink memory-bank/README.md (grammar comes from submodule)
MB_README="$PROJECT_ROOT/memory-bank/README.md"
MB_README_TARGET="../$SUBREPO_NAME/src/memory-bank/README.md"

if [ -d "$PROJECT_ROOT/memory-bank" ]; then
    echo ""
    echo "=== Memory Bank Setup ==="

    # Replace README with symlink
    if [ -L "$MB_README" ]; then
        echo "[OK] memory-bank/README.md symlink already exists"
    else
        [ -f "$MB_README" ] && rm "$MB_README"
        echo "[LINK] memory-bank/README.md -> $MB_README_TARGET"
        ln -s "$MB_README_TARGET" "$MB_README"
    fi

    # Ensure archive folder exists
    mkdir -p "$PROJECT_ROOT/memory-bank/archive"
fi

echo ""
echo "=== Setup Complete ==="
echo "AI agent is now enabled for this project."
