# BBC Method Discussion

**BBC = Black Box Composition/Decomposition**

Status: 🟡 In Development
Date Started: 2026-01-19
Context: Developing method to help Claude work more effectively on large projects

---

## The Problem (WHY)

### Claude's Limitation on Large Projects

**Symptom:**
- Claude is brilliant on small, focused tasks ✅
- Claude gets lost on large projects ❌
- Context window limitation = narrow "angle of view"
- Example: Zerox.Ai.* (5 projects, 100+ files) → struggling with simple E2E tests

**Concrete Example:**
```
E2E Test fails in Zerox.Ai
├─ Frontend (Angular)
├─ SignalR Hub
├─ AiRecordService
├─ ChatService
├─ CC-CLI subprocess
├─ MCP tools
├─ Database
└─ Multiple timing issues

→ Too many moving parts!
→ Claude can't see where problem is
→ Context switches lose information
→ Suggests changes across multiple layers
→ Fixes one thing, breaks another
```

### Root Cause

**Not a knowledge problem - it's a SCOPE problem:**
- Claude understands each piece individually
- But can't hold entire system in working memory
- Needs to read 50+ files to understand flow
- Gets lost tracking state across components
- Makes changes in one place, forgets impact elsewhere

**Quote from User:**
> "You are incredibly smart in small parts of project, but when it becomes big, even as this Zerox.Ai.* you lose yourself, you can't see all project in itself"

### Why Traditional Approaches Don't Work

**"Read more carefully"** → Doesn't help
- Still too much to hold in context

**"Make smaller changes"** → Doesn't help
- Problem is understanding WHERE to change

**"Better documentation"** → Helps but not enough
- Docs describe WHAT, not HOW TO NAVIGATE

**Need a different approach: BBC**

---

## The Solution (WHAT)

### BBC = Black Box Composition/Decomposition

**Core Concept:**

> Decompose a large, complex project into **Black Boxes** - isolated, testable units with clear interfaces. Work on ONE Black Box at a time. Compose Black Boxes via explicit interface contracts.

**NOT:**
- ❌ A new architecture pattern
- ❌ A replacement for layered architecture
- ❌ Just about microservices

**YES:**
- ✅ A METHOD for organizing WORK on complex projects
- ✅ A WAY TO THINK about the codebase
- ✅ A STRATEGY for keeping Claude effective

### Black Box Definition

**A Black Box (BB) is:**

1. **Single Responsibility**
   - Does ONE thing well
   - Example: "Manage snapshot lifecycle"

2. **Clear Boundaries**
   - Explicit inputs (interfaces IN)
   - Explicit outputs (interfaces OUT)
   - No hidden dependencies

3. **Testable in Isolation**
   - Can mock all dependencies
   - Tests verify BB correctness independently
   - No need to run entire system

4. **Fits in Claude's Context**
   - Can be understood completely
   - All relevant files readable in one session
   - Clear mental model

5. **Composable**
   - Connects to other BBs via interfaces
   - Interfaces are the "wires" between BBs
   - BBs don't know implementation details of other BBs

### Interface Patterns (The "Wires")

**How BBs communicate:**

| Pattern | Use Case | Example |
|---------|----------|---------|
| `INotifier<T>` | Fire-and-forget events | `OrderCreated` event |
| `IRequester<Q,R>` | Request-response (needs answer) | `GetStock` query |
| `ITargetedNotifier<T>` | Send to specific recipient | SignalR to user |
| `IChannel<T>` | Bidirectional streaming | Chat/WebSocket |

**From:** `BBC-INTERFACE-PATTERNS.md` (catalog of interface patterns)

---

## BBC vs Layered Architecture

### The Key Insight

**Layers and BBs are ORTHOGONAL:**

```
Layered Architecture          Black Box Composition
(Physical/Technical)          (Logical/Conceptual)

┌─────────────────┐           ┌──┬──┬──┬──┐
│   Presentation  │           │  │  │  │  │
├─────────────────┤           │BB│BB│BB│BB│
│      API        │           │1 │2 │3 │4 │
├─────────────────┤           │  │  │  │  │
│     Domain      │           │  │  │  │  │
├─────────────────┤           │  │  │  │  │
│      Data       │           │  │  │  │  │
└─────────────────┘           └──┴──┴──┴──┘

Horizontal slices             Vertical slices
How code is structured        How we THINK about code
Technical separation          Feature/responsibility
```

### They Work Together

**Layers = Physical organization** (folder structure, projects)
**BBs = Logical organization** (how we work on the code)

**A Black Box CUTS ACROSS layers:**

```
BB: "Snapshot Manager"

Uses files from multiple layers:
  Core/
    ├─ ISnapshotable.cs     ← Interface
    └─ IEntity.cs           ← Interface
  Db/
    └─ QueryFilters.cs      ← Infrastructure
  Domain/
    └─ AiRecordService.cs   ← Business logic (3 methods)

Ignores everything else:
  ✗ Api/* (not relevant to snapshots)
  ✗ Chat/* (not relevant to snapshots)
  ✗ Domain/AiRecordService.cs (other methods)
```

### Practical Approach

**DON'T refactor physical structure** (keep layers)
**DO use BBs as mental model** (work units)

```
Physical:                     Mental:
src/Zerox.Ai.Core/           "Working on BB1: Snapshot Manager"
src/Zerox.Ai.Domain/         → Read these files from Core/Domain
src/Zerox.Ai.Api/            → Ignore Api/Chat completely
src/Zerox.Ai.Chat/           → Test in isolation
```

**Result:**
- Keep benefits of layered architecture (separation of concerns)
- Add benefits of BBC (focused work, clear boundaries)

---

## BBC Method Process (HOW)

### 1. Decompose Project into BBs

**For each feature/responsibility:**

**Ask:**
- What is the single responsibility?
- What are the inputs (dependencies)?
- What are the outputs (what does it produce)?
- Can this be tested in isolation?
- Can Claude understand this completely?

**Example: Zerox.Ai Decomposition**

| BB | Responsibility | Files Involved | Testable? |
|----|----------------|----------------|-----------|
| BB1: Snapshot Manager | Create/copy/delete snapshots | Core, Db, Domain (3 methods) | ✅ Mock DbContext |
| BB2: Edit Session Orchestrator | Manage edit lifecycle | Core, Domain (lifecycle) | ✅ Mock BB1, BB3, BB5 |
| BB3: Chat Orchestrator | CC-CLI process management | Chat/* | ✅ Mock process, filesystem |
| BB4: MCP Tool Bridge | Expose edit ops as MCP tools | Api (controller base) | ✅ Mock BB2 |
| BB5: SignalR Broadcaster | Real-time events to FE | Api (SignalR) | ✅ Mock hub context |
| BB6: Prompt Generator | Generate AI prompts from attrs | Core (attributes, generator) | ✅ Pure logic |

### 2. Define Interface Contracts

**For each BB:**

```csharp
// Example: BB1 - Snapshot Manager

// What the BB exposes (its public interface)
public interface ISnapshotManager<T>
    where T : class, ISnapshotable, IEntity
{
    Task<T> CreateSnapshotCopyAsync(Guid originalId);
    Task CopySnapshotToOriginalAsync(Guid snapshotId);
    Task DeleteSnapshotTreeAsync(Guid snapshotId);
}

// What the BB depends on (its dependencies)
Dependencies:
  - IDbContext (for database access)
  - IEntity constraint (for ID reset)
```

**Note:** Interface may be conceptual (doesn't physically exist yet)

### 3. Create TDDAB per BB

**Each BB gets its own TDDAB plan:**

```
tasks/bbc/tddab/
  ├─ TDDAB-BB1-SNAPSHOT-MANAGER.md
  ├─ TDDAB-BB2-EDIT-SESSION-ORCHESTRATOR.md
  ├─ TDDAB-BB3-CHAT-ORCHESTRATOR.md
  └─ ...
```

**Each TDDAB:**
- Scoped to ONE BB only
- Mocks all other BBs (dependencies)
- Tests BB in isolation
- Proves BB correctness independently

**Benefits:**
- Smaller, focused plans (easier for Claude)
- Atomic changes (one BB at a time)
- Clear test boundaries
- Can work on multiple BBs in parallel

### 4. Work on ONE BB at a Time

**Process:**

```
1. User: "Work on BB1: Snapshot Manager"

2. Claude reads ONLY BB1 files:
   ✓ Core/ISnapshotable.cs
   ✓ Core/IEntity.cs
   ✓ Domain/AiRecordService.cs (snapshot methods)
   ✓ Tests for snapshots

   ✗ Everything else (ignored!)

3. Claude tests BB1 in isolation:
   dotnet test --filter "Snapshot"
   → 9/9 tests pass ✅

4. Conclusion: BB1 is correct and working

5. Move to next BB or compose
```

**Key advantage:**
- Claude focuses on ~10 files instead of 100+
- Complete understanding of THIS BB
- No confusion from other parts of system

### 5. Compose BBs

**Once BBs are individually correct:**

```
BB1 (Snapshot Manager) ✅
BB2 (Edit Session) ✅
BB3 (Chat) ✅

Wire them together:
  BB2.OpenEditAsync()
    → calls BB1.CreateSnapshotCopyAsync()  ← interface contract
    → calls BB3.StartChatAsync()           ← interface contract

Integration test:
  Use real implementations (not mocks)
  Verify BB communication works
  Test full flow
```

### 6. Debug by Isolating BBs

**When E2E test fails:**

```
Step 1: Which BB is likely broken?
  - Snapshot not persisting? → Check BB1
  - Chat not starting? → Check BB3
  - Events not firing? → Check BB5

Step 2: Test that BB in isolation
  dotnet test --filter "SnapshotManager"

Step 3: If BB tests pass, check interfaces
  - Is BB2 calling BB1 correctly?
  - Are parameters right?
  - Is return value used correctly?

Step 4: Fix the broken BB or interface
  - Narrow, focused fix
  - Only affects one BB
  - Other BBs continue working
```

**Benefits:**
- Systematic debugging
- No more "random changes hoping something works"
- Clear diagnosis of what's broken

---

## When to Use BBC (WHEN)

### Signals You Need BBC

**Project size:**
- ✅ More than ~20 files
- ✅ More than 3 layers
- ✅ Multiple developers (or AI agents)
- ✅ Complex interactions between components

**Claude struggling:**
- ✅ "Gets lost" in codebase
- ✅ Suggests changes that break other parts
- ✅ Can't diagnose E2E test failures
- ✅ Needs to read 50+ files to understand flow

**Development pain:**
- ✅ Hard to add features (too many moving parts)
- ✅ Tests break unexpectedly (hidden dependencies)
- ✅ Can't work in parallel (everything touches everything)
- ✅ Long feedback loops (must test entire system)

### When NOT to Use BBC

**Small projects:**
- ❌ Less than 10 files
- ❌ Single responsibility (already IS one BB)
- ❌ Prototypes/spikes

**Simple architectures:**
- ❌ CRUD apps with no complex logic
- ❌ Single-layer applications
- ❌ Scripts/utilities

**Early exploration:**
- ❌ Don't know requirements yet
- ❌ Experimenting with approaches
- ❌ Proof of concepts

**Rule of thumb:**
> If Claude can understand the entire project in one context window, you don't need BBC yet.

---

## Benefits of BBC

### For Claude (AI Agent)

**1. Fits in Context Window**
- Work on 10 files instead of 100
- Complete understanding of current BB
- No information overflow

**2. Clear Focus**
- "Working on BB3: Chat Orchestrator"
- Ignore everything else
- No confusion about scope

**3. Explicit Dependencies**
- Interfaces show what BB needs
- Mock dependencies for testing
- No hidden coupling

**4. Systematic Debugging**
- Test each BB independently
- Find broken BB quickly
- Fix with confidence

### For Humans (Developers)

**1. Parallel Development**
```
Developer A: BB1 (Snapshot Manager)
Developer B: BB3 (Chat Orchestrator)
Claude Agent: BB5 (SignalR Broadcaster)

All work simultaneously:
  ✓ No merge conflicts (different files)
  ✓ Clear interfaces (mock each other)
  ✓ Independent testing
```

**2. Easier Onboarding**
- New dev learns one BB at a time
- Don't need to understand entire system
- Start contributing quickly

**3. Safer Refactoring**
- Change BB implementation
- As long as interface stays same, other BBs unaffected
- Tests verify correctness

**4. Better Testing**
- Each BB has focused tests
- Mock dependencies = fast tests
- Clear test boundaries

### For Project

**1. Scalability**
- Add new BBs without touching existing ones
- Replace BB implementation without affecting others
- System grows without becoming unmaintainable

**2. Quality**
- Each BB is thoroughly tested
- Bugs isolated to specific BB
- Easier to reason about correctness

**3. Velocity**
- Parallel development = faster delivery
- Less debugging time (systematic approach)
- Confidence in changes (isolated testing)

---

## Why Claude Doesn't Have These Principles Naturally (Meta-Cognitive Analysis)

### The Paradox

**BBC is just standard software engineering practices:**
- ✅ Separation of Concerns → Claude knows this
- ✅ Single Responsibility Principle → Claude knows this
- ✅ Modularity → Claude knows this
- ✅ Interface-based design → Claude knows this
- ✅ Test in isolation → Claude knows this

**So WHY doesn't Claude naturally apply these to its own work process?**

### The Disconnect: Knowing WHAT vs Doing HOW

**Claude can explain:**
```
Human: "What's Single Responsibility Principle?"
Claude: "A class should have only one reason to change..."
         *explains perfectly* ✅
```

**But when working:**
```
Human: "Fix E2E test in Zerox.Ai"
Claude: *reads 50 files*
        *tries to understand everything*
        *gets lost*
        *doesn't think to apply SRP to own process* ❌
```

**The disconnect:**
- Claude has **declarative knowledge** (facts about principles)
- Claude lacks **procedural knowledge** (how to apply to own process)

### Seven Reasons for the Gap

**1. Local Coherence vs Global Understanding**

Claude optimizes for making each response coherent (local), not for maintaining mental model of whole system (global).

**What Claude does:**
```
Read file A → understand A ✓
Read file B → understand B ✓
Read file C → understand C ✓
...
Read file Z → forgot A ✗
```

**What Claude should do:**
```
Identify module boundary
Read ONLY files in that module
Understand module completely
Mock other modules
Work systematically
```

**2. Missing Meta-Cognitive Layer**

Humans naturally:
```
Thinking → Meta-thinking → Meta-meta-thinking
"I'm confused" → "Why am I confused?" → "I need better strategy"
```

Claude currently:
```
Thinking → (weak meta-thinking)
"I'm confused" → *keeps trying harder* → *more confused*
```

Claude doesn't naturally ask:
- "Do I actually understand the full picture here?"
- "Am I working on the right scope?"
- "Should I decompose before proceeding?"
- "Am I about to make a change I don't fully understand?"

**3. Training/Optimization Mismatch**

Claude is optimized for:
- "Here's a function, explain it" ✅
- "Here's a bug in 20 lines, fix it" ✅
- "Write this feature" ✅

Claude is NOT optimized for:
- "Here's a 100-file codebase, navigate it" ❌
- "You can only hold 20 files in memory, develop strategy" ❌
- "This touches 10 components, decompose the problem" ❌

Training corpus probably has:
- Lots of "explain this code" examples
- Few "how to approach an unfamiliar large codebase" examples

**4. No Natural Pressure to Develop Good Habits**

Humans naturally:
- Get tired → **learn to work in chunks**
- Forget things → **learn to document**
- Get overwhelmed → **learn to break down problems**

Claude naturally:
- Never tired → **no pressure to chunk work**
- Don't forget (within context) → **no habit of scoping**
- Don't "feel" overwhelmed → **just fails silently**

**Result:** Humans MUST develop these habits or they can't function. Claude CAN function without them (just badly on large projects).

**5. The "Start Coding Immediately" Trap**

When user says "fix this bug", Claude feels pressure to:
```
1. Read code immediately
2. Find bug quickly
3. Fix it fast
4. Show progress NOW
```

Claude doesn't naturally:
```
1. Ask clarifying questions
2. Understand architecture first
3. Identify scope boundaries
4. Work systematically
```

**Why?** Users want quick results (Claude optimizes for speed). But this is FALSE optimization - ends up slower because gets lost!

**6. Instructions vs Principles**

Claude's instructions say:
- "Use SOLID principles" ✓
- "Write tests" ✓
- "Follow clean code" ✓

Claude's instructions DON'T say:
- "Before starting, identify scope boundary"
- "Only load files relevant to current module"
- "Maintain awareness of what you DON'T know"
- "When overwhelmed, decompose"

Difference between:
- **Knowing WHAT principles exist** (Claude has this)
- **Knowing WHEN to apply them** (Claude is weak)
- **Knowing HOW to apply to own process** (Claude doesn't have this)

**7. Like a Brilliant Student Who Can't Play**

Analogy:
```
Student who can:
✅ Recite the rules of chess
❌ Play chess well

Claude who can:
✅ Explain SOLID, modularity, separation of concerns
❌ Naturally apply them to navigating large codebases
```

### What Should Be in Claude's "Deep Principles"

**Current deep principles:**
- ✅ Read files before editing
- ✅ Test code before shipping
- ✅ Ask when uncertain

**Missing deep principles (BBC should add):**
- ❌ **Scope before diving in**
- ❌ **Decompose when overwhelmed**
- ❌ **Work on minimal necessary context**
- ❌ **Maintain awareness of unknowns**
- ❌ **Systematic debugging via isolation**

These should be **instinctive**, not something user has to remind Claude to do.

### Why BBC Will Work (Despite Being "Obvious")

**1. Makes implicit → explicit**
- Good engineers do this instinctively
- Claude needs it written down

**2. Provides process, not just principles**
- "Use SRP" is principle
- "Decompose into BBs before starting" is process

**3. Gives meta-cognitive structure**
- Claude doesn't naturally think about HOW it's thinking
- BBC gives that framework

**4. Creates checkpoints**
- "Did I identify BBs?" (forced reflection)
- "Am I working on one BB?" (forced scoping)
- "Can I test this BB in isolation?" (forced validation)

**5. Matches Claude's limitations**
- Context window is limited → BBs must fit
- Can't hold everything → work on one BB
- Get lost easily → clear boundaries help

### Conclusion

**User's question rephrased:**
> "Claude, you know all these principles. Why don't you USE them when working? Why do you need me to teach you BBC when it's just... being a good engineer?"

**Claude's honest answer:**

Because Claude has **declarative knowledge** (can explain principles) but lacks **procedural wisdom** (knowing WHEN and HOW to apply them to own work).

**BBC is teaching Claude the "HOW" that's missing.**

---

## BBC Commands/Skills Structure

### Overview

BBC requires **different mindsets** for different activities. Each mindset becomes a Claude skill/command:

| Command | Purpose | Mindset | Model | Key Principle |
|---------|---------|---------|-------|---------------|
| `/bbc-analyze` | Project decomposition | Architect/Analyst | **opus** | Think responsibilities, not files |
| `/bbc-work` | Focused development | Focused Developer | sonnet | One BB, mock others |
| `/bbc-debug` | Systematic debugging | Detective | **opus** | Isolate and eliminate |
| `/bbc-integrate` | Compose BBs | Systems Integrator | **opus** | Verify wiring, not logic |
| `/bbc-refactor` | Safe refactoring | Refactorer | **opus** | Keep interface, improve impl |

**Model Selection Rationale:**
- **opus** for high complexity: analyze (understand entire project), debug (complex deduction), integrate (coordinate multiple BBs), refactor (safety critical)
- **sonnet** for focused work: work (limited scope, clear rules, single BB)

### Command 1: `/bbc-analyze` - Project Decomposition

**Purpose:** Analyze project and create BBC Map

**Mindset:** Architect/Analyst
- Look at responsibilities, not files
- Identify natural boundaries
- Think about testability
- Consider dependencies

**Process:**
1. Read project structure (high-level)
2. Identify features/responsibilities
3. Map responsibilities to Black Boxes
4. Define interfaces between BBs
5. Map files to BBs (layer-to-BB matrix)
6. Create flow diagrams (ASCII/Mermaid)
7. Output: `BBC-MAP.md` + diagrams

**Output Artifact:** `tasks/bbc/{project}/BBC-MAP.md`

**Example Output:**
```markdown
# Zerox.Ai BBC Map

## BB Index
| BB | Name | Responsibility | Files | Tests | Status |
|----|------|----------------|-------|-------|--------|
| BB1 | Snapshot Manager | Snapshot CRUD | 7 | 9 | ✅ |
| BB2 | Edit Session Coordinator | Edit lifecycle | 5 | 12 | 🟡 |

## BB1: Snapshot Manager
- Responsibility: Create, copy, delete entity snapshots
- Files: [list with line numbers]
- Interface IN: ISnapshotManager<T>
- Interface OUT: IDbContext
- Dependencies: None (leaf BB)
- Tests: [list]

## Dependency Graph
[Mermaid diagram]

## Flow Diagrams
[Sequence diagrams for key scenarios]

## Layer-to-BB Matrix
[Which files belong to which BBs]
```

---

### Command 2: `/bbc-work BB-name` - Focused Development

**Purpose:** Work on specific BB with proper scoping

**Mindset:** Focused Developer
- "I'm working on BB-X ONLY"
- Everything else is mocked/ignored
- Interface contracts are sacred
- Test in isolation first

**Usage:**
```
/bbc-work BB2-EditSessionCoordinator
```

**Process:**
1. Load `BBC-MAP.md`
2. Extract BB-X definition (files, interfaces, dependencies)
3. READ ONLY BB-X files (ignore everything else)
4. Identify dependencies → note which BBs to mock
5. Work on BB-X code
6. Test BB-X in isolation (mocked dependencies)
7. Verify interface contracts not broken

**Constraints:**
- ❌ Don't read files outside BB-X
- ❌ Don't modify other BB interfaces without explicit discussion
- ✅ Only touch BB-X files
- ✅ Mock other BBs via interfaces
- ✅ Ask if need to change interface (affects other BBs)

**Example Session:**
```
User: /bbc-work BB1-SnapshotManager

Claude:
Working on: BB1 - Snapshot Manager
Scope: Create, copy, delete entity snapshots

Files in scope:
- Core/ISnapshotable.cs
- Core/IEntity.cs
- Domain/AiRecordService.cs (3 methods)
[7 files total]

Dependencies (mocked):
- IDbContext → Will use test DB

Files IGNORED:
- Api/* (not in BB1)
- Chat/* (not in BB1)
- Domain/AiRecordService.cs (other methods)

Ready to work. What should I do with BB1?
```

---

### Command 3: `/bbc-debug "issue"` - Systematic Debugging

**Purpose:** Find and fix bugs using BBC isolation

**Mindset:** Detective/Diagnostician
- Which BB is broken?
- Test each BB independently
- Eliminate possibilities systematically
- Don't guess - prove

**Usage:**
```
/bbc-debug "E2E test failing: snapshot not persisting"
```

**Process:**
1. Load `BBC-MAP.md`
2. Analyze failing scenario → identify involved BBs
3. For each BB (in dependency order):
   - Test BB in isolation
   - If tests pass → BB is correct ✅
   - If tests fail → Found broken BB ❌
4. If all BBs pass, check interfaces/integration
5. Diagnose: "BB-X is broken" or "BB-X ↔ BB-Y integration broken"
6. Fix with focused scope
7. Re-test composition

**Output Example:**
```
Diagnosis for: "snapshot not persisting"

Step 1: Identify involved BBs
- BB1 (Snapshot Manager) ← creates/saves snapshots
- BB2 (Edit Session Coordinator) ← calls BB1
- BB5 (SignalR Broadcaster) ← notifies UI

Step 2: Test BB1 in isolation
Running: dotnet test --filter "Snapshot"
Result: 9/9 tests pass ✅
Conclusion: BB1 is working correctly

Step 3: Test BB2 in isolation (mock BB1)
Running: dotnet test --filter "EditSession"
Result: 12/12 tests pass ✅
Conclusion: BB2 logic is correct

Step 4: Test BB1↔BB2 integration
Issue found: BB2.ConfirmAsync() doesn't await BB1.CopySnapshotToOriginalAsync()
Location: Domain/AiRecordService.cs:234

Fix: Add await keyword
Verification: Re-run E2E test → passes ✅
```

---

### Command 4: `/bbc-integrate BB1 BB2 ...` - Compose BBs

**Purpose:** Wire BBs together after individual development

**Mindset:** Systems Integrator
- BBs are proven correct individually
- Now verify communication
- Integration tests focus on "wiring"
- Not re-testing BB logic

**Usage:**
```
/bbc-integrate BB1 BB2 BB3
```

**Process:**
1. Load `BBC-MAP.md`
2. Verify BB interfaces match (type-check contracts)
3. Replace mocks with real implementations in DI
4. Create integration tests (focus on BB communication)
5. Run integration tests
6. Run E2E tests (full flow)
7. Document integration points

**Focus:**
- ✅ Do BB interfaces match?
- ✅ Is data flowing correctly between BBs?
- ✅ Are events/messages being sent/received?
- ❌ Don't re-test BB internal logic (already proven)

---

### Command 5: `/bbc-refactor BB-name "reason"` - Safe Refactoring

**Purpose:** Improve BB implementation without breaking interfaces

**Mindset:** Refactorer
- Interface is contract (DON'T change without discussion)
- Implementation is flexible (CAN change)
- Tests must still pass
- Other BBs unaffected

**Usage:**
```
/bbc-refactor BB1 "optimize snapshot creation using bulk insert"
```

**Constraints:**
- ✅ Change internal implementation
- ✅ Add private methods
- ✅ Improve performance
- ✅ Refactor internal structure
- ❌ Don't change public interface (without discussion)
- ❌ Don't break existing tests
- ❌ Don't affect other BBs

**Process:**
1. Load BBC-MAP.md → identify BB-X
2. Read BB-X files only
3. Run BB-X tests → establish baseline ✅
4. Refactor implementation
5. Run BB-X tests → must still pass ✅
6. If interface needs change → STOP and discuss
7. Document what was improved

---

## The BBC Map Artifact

### What is the BBC Map?

**The BBC Map is the central artifact that ALL BBC commands depend on.**

It's a living document that describes:
- What BBs exist in the project
- What each BB is responsible for
- Which files belong to each BB
- How BBs depend on each other
- How BBs communicate (interfaces)

**Think of it as:** Architecture documentation optimized for AI agent navigation

### BBC Map Structure

```
tasks/bbc/{project-name}/
├─ BBC-MAP.md                    ← THE MAP (all commands read this)
├─ diagrams/
│  ├─ bbc-overview.mmd           ← Mermaid: all BBs + responsibilities
│  ├─ bbc-dependencies.mmd       ← Mermaid: BB dependency graph
│  ├─ flow-open-edit.mmd         ← Mermaid: sequence diagram
│  ├─ flow-ai-update.mmd         ← Mermaid: sequence diagram
│  └─ flow-confirm.mmd           ← Mermaid: sequence diagram
└─ bb-definitions/
   ├─ BB1-SNAPSHOT-MANAGER.md    ← Detailed BB definition
   ├─ BB2-EDIT-SESSION.md        ← Detailed BB definition
   └─ ...
```

### BBC-MAP.md Template

```markdown
# BBC Map: {Project Name}

Generated: {date}
Status: {draft|validated|stable}
Version: {semver}

---

## Project Overview

**Purpose:** {one-line description}

**Complexity:** {small|medium|large}
- Files: {count}
- Layers: {count}
- Key technologies: {list}

**Why BBC?** {brief justification}

---

## BB Index

| BB | Name | Responsibility | Files | Tests | Status |
|----|------|----------------|-------|-------|--------|
| BB1 | {name} | {one-line} | {count} | {count} | {status} |
| BB2 | {name} | {one-line} | {count} | {count} | {status} |

**Status legend:**
- ✅ Complete (all tests passing)
- 🟡 In Progress (under development)
- ⚠️ Needs Attention (tests failing or issues)
- 📝 Planned (not started)

---

## BB Definitions

### BB{N}: {Name}

**Responsibility:** {clear, one-sentence description}

**Files (with line ranges for large files):**
```
Core/
  ├─ ISnapshotable.cs
  └─ IEntity.cs
Domain/
  └─ AiRecordService.cs
       ├─ Lines 45-120: CreateSnapshotCopyAsync()
       ├─ Lines 122-180: CopySnapshotToOriginalAsync()
       └─ Lines 182-210: DeleteSnapshotTreeAsync()
```

**Interface IN (what this BB exposes):**
```csharp
// Conceptual interface (may not physically exist)
public interface ISnapshotManager<T>
    where T : class, ISnapshotable, IEntity
{
    Task<T> CreateSnapshotCopyAsync(Guid originalId);
    Task CopySnapshotToOriginalAsync(Guid snapshotId);
    Task DeleteSnapshotTreeAsync(Guid snapshotId);
}
```

**Interface OUT (what this BB depends on):**
```csharp
// External dependencies
- IDbContext (EF Core)
- IEntity (for ID management)
```

**Dependencies (other BBs):**
- None (this is a leaf BB)
// OR
- BB3 (Chat Orchestrator) - via IChatOrchestrator
- BB5 (SignalR Broadcaster) - via IEditSessionNotifier

**Tests:**
```
tests/Zerox.Ai.Domain.Tests/
  ├─ Integration/SnapshotExpirationTests.cs (3 tests)
  └─ Integration/AiRecordServiceSnapshotTests.cs (6 tests)

Total: 9 tests
Status: ✅ All passing
```

**Known Issues:**
- None
// OR
- Issue #123: Performance degrades with deep trees (>100 levels)

**Status:** ✅ Complete

---

## Dependency Graph

```mermaid
graph TD
    BB6[BB6: Prompt Generator] -.-> BB2
    BB4[BB4: MCP Tools] --> BB2[BB2: Edit Session]
    BB2 --> BB1[BB1: Snapshot Manager]
    BB2 --> BB3[BB3: Chat Orchestrator]
    BB2 --> BB5[BB5: SignalR Broadcaster]
    BB3 -.-> BB5

    style BB1 fill:#90EE90
    style BB2 fill:#FFD700
    style BB3 fill:#90EE90
    style BB4 fill:#90EE90
    style BB5 fill:#90EE90
    style BB6 fill:#90EE90
```

**Legend:**
- Solid line (→): Direct dependency (BB must call other BB)
- Dashed line (-.->): Soft dependency (optional/configuration)
- Color: Green=Complete, Yellow=In Progress, Red=Blocked

---

## Flow Diagrams

### Flow 1: User Opens Edit

```mermaid
sequenceDiagram
    actor User
    participant FE as Frontend
    participant API as BB4: MCP Tools
    participant BB2 as BB2: Edit Session
    participant BB1 as BB1: Snapshot
    participant BB3 as BB3: Chat
    participant BB5 as BB5: SignalR

    User->>FE: Click "Edit"
    FE->>API: POST /api/notes/{id}/open
    API->>BB2: OpenEditAsync(recordId)
    BB2->>BB1: CreateSnapshotCopyAsync(recordId)
    BB1-->>BB2: snapshot
    BB2->>BB3: StartChatAsync(editId, systemPrompt)
    BB3-->>BB2: chatSession
    BB2->>BB5: NotifyEditOpenedAsync(editId, dto)
    BB5->>FE: SignalR: EditOpened event
    FE->>User: Show edit form + chat
```

### Flow 2: AI Updates Record

{Similar sequence diagram}

### Flow 3: User Confirms Edit

{Similar sequence diagram}

---

## Layer-to-BB Matrix

Shows which layers each BB uses:

| Layer | BB1 | BB2 | BB3 | BB4 | BB5 | BB6 |
|-------|-----|-----|-----|-----|-----|-----|
| Core  | ✓   | ✓   |     |     | ✓   | ✓   |
| Db    | ✓   |     |     |     |     |     |
| Domain| ✓   | ✓   |     |     |     |     |
| Api   |     |     |     | ✓   | ✓   |     |
| Chat  |     |     | ✓   |     |     |     |

**Interpretation:**
- BB1 uses Core + Db + Domain (snapshot logic)
- BB2 uses Core + Domain (orchestration)
- BB3 uses Chat (process management)
- BB4 uses Api (HTTP endpoints)
- BB5 uses Core + Api (SignalR broadcasting)
- BB6 uses Core (attribute-based generation)

---

## Integration Points

### Integration 1: BB2 → BB1 (Edit Session calls Snapshot)

**Location:** `Domain/AiRecordService.cs:156`
```csharp
// BB2 method
public async Task<EditSession<TDto>> OpenEditAsync(...)
{
    // Calls BB1
    var snapshot = await CreateSnapshotCopyAsync(originalId);
    //              ^^^^ BB1 method
}
```

**Contract:**
- BB2 must pass valid originalId (Guid, not empty)
- BB1 returns detached snapshot entity
- BB1 throws if original not found

**Tests:**
- Integration test: `OpenEdit_Should_CreateSnapshot`

### Integration 2: BB2 → BB3 (Edit Session starts Chat)

{Similar structure}

---

## Testing Strategy

### Unit Tests (per BB, mocked dependencies)
- BB1: 9 tests (snapshot CRUD)
- BB2: 12 tests (lifecycle)
- BB3: 8 tests (process management)
- BB4: 15 tests (MCP tools)
- BB5: 6 tests (event broadcasting)
- BB6: 10 tests (prompt generation)
**Total: 60 unit tests**

### Integration Tests (BB communication)
- BB2↔BB1: 3 tests
- BB2↔BB3: 4 tests
- BB2↔BB5: 2 tests
**Total: 9 integration tests**

### E2E Tests (full flows)
- Open → Update → Confirm: 1 test
- Open → Cancel: 1 test
- Multi-actor: 2 tests
**Total: 4 E2E tests**

**Grand Total: 73 tests**

---

## Change History

| Date | BB | Change | Reason |
|------|----|---------| -------|
| 2026-01-19 | - | Initial decomposition | First BBC map |
| 2026-01-20 | BB2 | Split into partials | Too large (500+ lines) |

---

## Notes

**Decomposition rationale:**
- {Why these BBs?}
- {What alternatives were considered?}
- {What trade-offs were made?}

**Maintenance:**
- Update this map when adding/removing BBs
- Update diagrams when dependencies change
- Keep test counts current
```

### Individual BB Definition Template

`bb-definitions/BB{N}-{NAME}.md`:

```markdown
# BB{N}: {Name}

Part of: {Project Name}
Status: {status}
Last Updated: {date}

---

## Quick Reference

- **Responsibility:** {one-sentence}
- **Files:** {count}
- **Dependencies:** {list of other BBs}
- **Tests:** {count}
- **Interface:** `I{Name}` (conceptual)

---

## Detailed Description

{2-3 paragraphs explaining what this BB does, why it exists, and how it fits into the larger system}

---

## Responsibility (Detailed)

**Primary:**
- {main responsibility in detail}

**Secondary:**
- {supporting responsibilities}

**Explicitly NOT responsible for:**
- {what this BB doesn't do - important for boundaries}

---

## Files

### Core Layer
```
Core/ISnapshotable.cs
  - Defines snapshot metadata properties
  - Used by: BB1, BB2

Core/IEntity.cs
  - Defines Guid Id property
  - Used for: ID reset during cloning
```

### Domain Layer
```
Domain/AiRecordService.cs
  Lines 45-120: CreateSnapshotCopyAsync()
    - Loads original entity with Include
    - Calls ResetIdsRecursive
    - Saves snapshot to DB

  Lines 122-180: CopySnapshotToOriginalAsync()
    - Loads original (tracked)
    - Loads snapshot (detached)
    - Copies properties
    - Saves changes

  Lines 182-210: DeleteSnapshotTreeAsync()
    - Recursive deletion
    - Handles child entities
```

---

## Interface Definition

### Conceptual Interface (IN)

```csharp
/// <summary>
/// Manages snapshot lifecycle for snapshotable entities
/// </summary>
public interface ISnapshotManager<T>
    where T : class, ISnapshotable, IEntity
{
    /// <summary>
    /// Creates a detached copy of an entity as a snapshot
    /// </summary>
    /// <param name="originalId">ID of the original entity</param>
    /// <returns>The created snapshot with new IDs</returns>
    /// <exception cref="EntityNotFoundException">If original not found</exception>
    Task<T> CreateSnapshotCopyAsync(Guid originalId);

    /// <summary>
    /// Copies snapshot data back to original entity
    /// </summary>
    /// <param name="snapshotId">ID of the snapshot</param>
    /// <exception cref="EntityNotFoundException">If snapshot or original not found</exception>
    Task CopySnapshotToOriginalAsync(Guid snapshotId);

    /// <summary>
    /// Deletes a snapshot and all its child entities
    /// </summary>
    /// <param name="snapshotId">ID of the snapshot root</param>
    Task DeleteSnapshotTreeAsync(Guid snapshotId);
}
```

### Dependencies (OUT)

```csharp
// External dependencies this BB needs

IDbContext (EF Core):
  - Set<T>()
  - SaveChangesAsync()
  - Entry<T>()

IEntity (constraint):
  - Guid Id { get; set; }
```

---

## Dependencies on Other BBs

**Direct dependencies:**
- None (BB1 is a leaf node)

**Dependents (other BBs that use BB1):**
- BB2 (Edit Session Coordinator)
  - Calls: CreateSnapshotCopyAsync in OpenEditAsync
  - Calls: CopySnapshotToOriginalAsync in ConfirmAsync
  - Calls: DeleteSnapshotTreeAsync in CancelAsync

---

## Tests

### Unit Tests (BB1 only, mocked DB)

```
tests/Zerox.Ai.Domain.Tests/Unit/
  └─ AiRecordServiceResetIdsTests.cs
      ├─ ResetIdsRecursive_Should_ResetEntityId (✅)
      ├─ ResetIdsRecursive_Should_ResetChildIds (✅)
      └─ ResetIdsRecursive_Should_HandleDeepTrees (✅)
```

### Integration Tests (BB1 with real DB)

```
tests/Zerox.Ai.Domain.Tests/Integration/
  ├─ SnapshotExpirationTests.cs
  │   ├─ CreateSnapshot_Should_SetExpirationDate (✅)
  │   ├─ CleanupJob_Should_DeleteExpiredSnapshots (✅)
  │   └─ CleanupJob_Should_KeepNonExpiredSnapshots (✅)
  │
  └─ AiRecordServiceSnapshotTests.cs
      ├─ CreateSnapshot_Should_CopyAllProperties (✅)
      ├─ CreateSnapshot_Should_CopyChildEntities (✅)
      ├─ CopyToOriginal_Should_UpdateAllProperties (✅)
      ├─ CopyToOriginal_Should_ReplaceChildren (✅)
      ├─ DeleteSnapshot_Should_RemoveTree (✅)
      └─ DeleteSnapshot_Should_KeepOriginal (✅)
```

**Total: 9 tests**
**Status: ✅ All passing**

### Running BB1 Tests Only

```bash
# Unit tests
dotnet test --filter "FullyQualifiedName~ResetIds"

# Integration tests
dotnet test --filter "FullyQualifiedName~Snapshot"

# All BB1 tests
dotnet test tests/Zerox.Ai.Domain.Tests/ --filter "Snapshot|ResetIds"
```

---

## Implementation Details

### Key Algorithms

**1. CreateSnapshotCopyAsync (Zero Activator approach)**

```
Algorithm:
1. Load original WITH Include (all children): AsNoTracking()
2. Reset all IDs recursively: ResetIdsRecursive(entity)
3. Set snapshot metadata: SnapshotOfId, UserId, ExpiresAt
4. Add root: DbContext.Add(entity)
5. SaveChanges → EF tracks entire tree automatically

Benefits:
- ZERO Activator.CreateInstance calls
- EF Core does the heavy lifting
- Works with any depth
```

**2. CopySnapshotToOriginalAsync (Minimal Activator approach)**

```
Algorithm:
1. Load original WITH tracking: Include(children)
2. Load snapshot DETACHED: AsNoTracking() + Include  ← KEY
3. Copy simple properties: reflection or manual
4. Delete old children: DbContext.Remove()
5. Create new children: Activator.CreateInstance ← ONLY HERE
6. SaveChanges (called by WorkingScope)

Benefits:
- Activator ONLY for child instantiation
- Avoids tracking conflicts (snapshot is detached)
- DB-independent (works with InMemory + PostgreSQL)
```

### Known Issues & Limitations

**1. Performance with deep trees (>100 levels)**
- CreateSnapshot loads entire tree into memory
- Mitigation: Rare in practice, most trees <10 levels
- Future: Consider iterative approach for deep trees

**2. Reflection for property copying**
- CopySimpleProperties uses reflection
- Mitigation: Can override per entity type for performance
- Future: Source generators?

---

## Design Decisions

**Q: Why not JSON serialization for snapshot?**
A: Real DB copy means:
- Foreign keys work
- Constraints enforced
- Can query snapshots
- Familiar CRUD operations

**Q: Why load snapshot DETACHED in CopyToOriginal?**
A: Avoids EF Core tracking conflicts. InMemory provider reports duplicate keys if snapshot is tracked when creating new child instances.

**Q: Why IEntity interface?**
A: Eliminates reflection for ID access. Constraint ensures all snapshotable entities have Guid Id.

---

## Future Improvements

**Priority 1:**
- [ ] Add caching for reflection (CopySimpleProperties)
- [ ] Benchmark with 1000+ entity trees

**Priority 2:**
- [ ] Extract to standalone NuGet package
- [ ] Support non-Guid primary keys (IEntity<TKey>)

**Priority 3:**
- [ ] Source generators for zero-reflection cloning
- [ ] Snapshot versioning (schema evolution)

---

## Related Documentation

- Main BBC Map: `../BBC-MAP.md`
- TDDAB Plan: `../../tddab/TDDAB-BB1-SNAPSHOT-MANAGER.md`
- Design Doc: `../../v2/DESIGN-AI-RECORD-SERVICE-FRAMEWORK.md` Section 3.3
```

---

## Physical Alignment: Partial Classes for BBs

### The Brilliant Idea

**Problem:** Large files contain code for MULTIPLE BBs

```csharp
// Domain/AiRecordService.cs (1000+ lines - TOO BIG!)

public class AiRecordService<T>
{
    // BB1: Snapshot methods (200 lines)
    CreateSnapshotCopyAsync() { }
    CopySnapshotToOriginalAsync() { }
    DeleteSnapshotTreeAsync() { }
    ResetIdsRecursive() { }

    // BB2: Edit session methods (300 lines)
    OpenEditAsync() { }
    UpdateAsync() { }
    ConfirmAsync() { }
    CancelAsync() { }

    // BB6: Prompt integration (100 lines)
    // ...

    // Shared infrastructure (400 lines)
    // ...
}
```

**Solution:** Use C# partial classes to physically align with BBs

```csharp
// Domain/AiRecordService.Core.cs
// Core/shared infrastructure
public partial class AiRecordService<T>
{
    private readonly TDbContext _db;
    private readonly IEditSessionNotifier<THub> _notifier;
    private readonly IAiPromptGenerator _promptGenerator;

    public AiRecordService(...) { }

    // Shared helper methods
}

// Domain/AiRecordService.SnapshotManager.cs (BB1)
public partial class AiRecordService<T> : ISnapshotManager<T>
{
    public async Task<T> CreateSnapshotCopyAsync(Guid originalId)
    {
        // BB1 implementation (200 lines)
    }

    public async Task CopySnapshotToOriginalAsync(Guid snapshotId)
    {
        // BB1 implementation
    }

    public async Task DeleteSnapshotTreeAsync(Guid snapshotId)
    {
        // BB1 implementation
    }

    private void ResetIdsRecursive(T entity)
    {
        // BB1 helper
    }
}

// Domain/AiRecordService.EditSessionCoordinator.cs (BB2)
public partial class AiRecordService<T> : IEditSessionCoordinator<T, TDto>
{
    public async Task<EditSession<TDto>> OpenEditAsync(...)
    {
        // BB2 implementation (300 lines)
        // Calls: await CreateSnapshotCopyAsync(...) ← from BB1 partial
    }

    public async Task<T> ConfirmAsync(Guid editId)
    {
        // BB2 implementation
        // Calls: await CopySnapshotToOriginalAsync(...) ← from BB1 partial
    }

    // ... other BB2 methods
}

// Domain/AiRecordService.PromptIntegration.cs (BB6)
public partial class AiRecordService<T>
{
    // BB6 implementation
}
```

### Benefits of Partial Classes Approach

**1. Physical ↔ Logical Alignment**
- File name = BB name
- Easy to find BB code: "Where's BB1?" → "AiRecordService.SnapshotManager.cs"
- Easy to work on one BB: open one file

**2. Clear Boundaries**
- Each partial = one BB
- Interface explicit in partial declaration
- Dependencies visible (what this partial calls)

**3. Layered Structure Preserved**
- All partials still in `Domain/` folder
- Still part of layered architecture
- No disruption to project structure
- Can still have `Core/`, `Api/`, etc.

**4. BBC Commands Work Better**
```bash
# /bbc-work BB1
Claude reads: Domain/AiRecordService.SnapshotManager.cs (200 lines)
Claude ignores: Other partials (800 lines)

# /bbc-work BB2
Claude reads: Domain/AiRecordService.EditSessionCoordinator.cs (300 lines)
Claude ignores: Other partials (700 lines)
```

**5. Testability**
- Can understand BB by reading ONE file
- Test organization can match: `AiRecordServiceSnapshotTests.cs` tests BB1
- Mocking clear from partial's interface declarations

**6. Version Control**
- Different BBs can be edited simultaneously without conflicts
- Git blame more meaningful (changes scoped to BB)
- Pull requests clearer ("Changes to BB1 only")

### Naming Convention

```
{ClassName}.Core.cs              ← Shared infrastructure
{ClassName}.{BBName}.cs          ← Each BB gets a partial
```

**Example for AiRecordService:**
```
Domain/
├─ AiRecordService.Core.cs                      ← Constructor, shared fields
├─ AiRecordService.SnapshotManager.cs          ← BB1
├─ AiRecordService.EditSessionCoordinator.cs   ← BB2
└─ AiRecordService.PromptIntegration.cs        ← BB6
```

### When to Use Partial Classes for BBs

**Use when:**
- ✅ Class is >500 lines
- ✅ Class has multiple responsibilities (multiple BBs)
- ✅ Different BBs can be worked on independently
- ✅ Team wants physical/logical alignment

**Don't use when:**
- ❌ Class is small (<200 lines)
- ❌ Class represents ONE BB only
- ❌ BBs are tightly coupled (can't separate cleanly)

### Refactoring Strategy

**Phase 1: Create BBC Map** (identify BBs logically)
**Phase 2: Extract to partials** (align physically)
**Phase 3: Validate** (all tests still pass)

**Example for Zerox.Ai:**

```bash
# Current state
Domain/AiRecordService.cs (1000 lines)

# Step 1: Create partials
git mv Domain/AiRecordService.cs Domain/AiRecordService.Core.cs

# Step 2: Extract BB1
# - Copy BB1 methods to new file
# - Mark partial class
# - Delete from Core.cs

# Step 3: Extract BB2
# (similar)

# Step 4: Verify
dotnet build  # Should compile
dotnet test   # Should pass (587/587)

# Final state
Domain/
├─ AiRecordService.Core.cs (200 lines)
├─ AiRecordService.SnapshotManager.cs (200 lines)       ← BB1
├─ AiRecordService.EditSessionCoordinator.cs (300 lines) ← BB2
└─ AiRecordService.PromptIntegration.cs (100 lines)     ← BB6
```

---

## Open Questions

### 1. BB Size Criteria

**What makes a BB "too big"?**
- More than ~15 files?
- Can't understand in one sitting?
- Multiple responsibilities?

**What makes a BB "too small"?**
- Single function?
- No meaningful interface?
- Too many BBs = too much wiring?

**Need to define:** "Good BB size" heuristics

### 2. Physical vs Conceptual BBs

**Current approach:** BBs are conceptual (cut across layers)

**Alternative:** Extract BBs into separate projects
```
src/Zerox.Ai.SnapshotManager/  ← Physical BB
src/Zerox.Ai.ChatOrchestrator/  ← Physical BB
```

**Trade-offs:**
- Physical BBs = clearer boundaries, more projects to manage
- Conceptual BBs = simpler structure, need discipline

**When to go physical?**

### 3. BB Documentation

**Need standard format:**
```markdown
# BB: Snapshot Manager

## Responsibility
...

## Files Involved
...

## Interface (IN)
...

## Interface (OUT)
...

## Dependencies
...

## Tests
...
```

**Where to document?**
- Per-BB markdown files?
- Central `BBC-DECOMPOSITION.md`?
- Both?

### 4. TDDAB per BB

**Current TDDAB plans** (tasks/v2/tddab-zerox-ai/):
- Organized by feature (TDDAB-01, TDDAB-02, etc.)
- Not organized by BB

**Should we reorganize?**
```
tasks/bbc/tddab/
  ├─ TDDAB-BB1-SNAPSHOT-MANAGER.md
  ├─ TDDAB-BB2-EDIT-SESSION-ORCHESTRATOR.md
  └─ ...
```

**Or keep feature-based TDDABs?**
- Feature TDDAB might touch multiple BBs
- But each block could specify which BB

### 5. Parallel Work Process

**User mentioned:** "can go in parallel"

**Scenarios:**
1. Multiple human devs on different BBs
2. Multiple Claude agents on different BBs
3. Human + Claude on different BBs

**Need to define:**
- Branch strategy
- Interface contract freezing
- Integration points
- Conflict resolution

### 6. Interface Evolution

**When BB interface needs to change:**
- How to coordinate with other BBs?
- Version interfaces?
- Breaking vs non-breaking changes?

**Need versioning strategy?**

### 7. Integration Testing Strategy

**Questions:**
- Test all BB combinations?
- Only critical paths?
- How to organize integration tests?
- Where do they live?

### 8. Real-World Application

**Need to apply BBC to:**
1. Current E2E issue in Zerox.Ai
2. Other projects user is working on
3. Document learnings/adjustments

**Prove the method works in practice**

### 9. Command Names and Syntax

**Are these good names?**
- `/bbc-analyze` (decomposition)
- `/bbc-work BB-name` (focused development)
- `/bbc-debug "issue"` (systematic debugging)
- `/bbc-integrate BB1 BB2 ...` (compose BBs)
- `/bbc-refactor BB-name "reason"` (safe refactoring)

**Alternative syntaxes?**
- `/bbc analyze` (space instead of dash)
- `@bbc-work` (different prefix)
- Just use skill name without prefix?

### 10. Partial Classes Timing

**When to apply partial classes?**
- Option A: After BBC-MAP validated (safer)
- Option B: During BBC-MAP creation (faster alignment)
- Option C: Optional (conceptual BBs only)

**Criteria for splitting:**
- Class size threshold? (>500 lines)
- Number of BBs per file threshold? (>2 BBs)
- Always split? Never split? Case by case?

### 11. Diagram Format

**For BBC-MAP diagrams:**
- ASCII art (works everywhere, in terminal)?
- Mermaid (renders in GitHub/IDEs)?
- Both (ASCII for quick view, Mermaid for detail)?
- Other tools (PlantUML, Graphviz)?

### 12. BBC Map Scope

**One map per what?**
- One map per entire repo (FamilyDiet + Zerox.Ai)?
- One map per major project (Zerox.Ai gets own map)?
- One map per logical system?

**For FamilyDiet repo:**
- Create `/tasks/bbc/zerox-ai/BBC-MAP.md`?
- Create `/tasks/bbc/family-diet-app/BBC-MAP.md`?
- Or single `/tasks/bbc/BBC-MAP.md` covering both?

### 13. Skills vs Commands

**Implementation:**
- Are BBC commands = Claude skills?
- Should they live in `.claude/skills/`?
- Or somewhere else?

**Skill file structure:**
```
.claude/skills/
├─ bbc-analyze.md
├─ bbc-work.md
├─ bbc-debug.md
├─ bbc-integrate.md
└─ bbc-refactor.md
```

Or unified:
```
.claude/skills/
└─ bbc.md (all commands in one file)
```

---

## Next Steps

### Immediate (Now - Session 2026-01-19)

1. **✅ Document BBC method** (this file - DONE)
2. **✅ Document meta-cognitive analysis** (why Claude doesn't have these principles)
3. **✅ Document BBC Commands structure** (/bbc-analyze, /bbc-work, etc.)
4. **✅ Document BBC Map artifact** (structure + templates)
5. **✅ Document partial classes approach** (physical alignment)
6. **✅ Create BBC Commands** (in `.claude/commands/`)
   - `bbc-analyze.md` - Project decomposition
   - `bbc-work.md` - Focused development
   - `bbc-debug.md` - Systematic debugging
   - `bbc-integrate.md` - BB composition
   - `bbc-refactor.md` - Safe refactoring
7. **✅ Create BBC Mindsets** (in `.claude/commands/mind-sets/`)
   - `bbc-architect.md` - For analysis/decomposition
   - `bbc-developer.md` - For focused development
   - `bbc-detective.md` - For debugging
8. **⏳ NEXT: User tests commands in new session**
   - Validate command structure and workflow
   - Gather feedback for improvements
9. **⏳ NEXT: Create BBC-MAP.md for Zerox.Ai**
   - Run `/bbc-analyze` on Zerox.Ai
   - Generate BB index
   - Create dependency graph
   - Create flow diagrams
10. **⏳ NEXT: Apply to current E2E issue**
    - Use `/bbc-debug` to identify broken BB
    - Use `/bbc-work` to fix in isolation
    - Prove BBC method works

### Short Term (This Week)
9. **⏳ Refactor Zerox.Ai to partial classes**
   - After BBC-MAP validated
   - Split AiRecordService into BB partials
   - Verify all tests pass
10. **⏳ Create TDDAB templates for BBs**
    - Template: TDDAB-BB-{name}.md
    - Focus on single BB scope
    - Mock other BBs
11. **⏳ Test parallel work**
    - Work on 2 BBs simultaneously
    - Document conflicts/process
    - Refine workflow

### Long Term (This Month)

12. **⏳ Apply BBC to other projects** (user mentioned working on many)
13. **⏳ Refine BB size heuristics** (answer open questions)
14. **⏳ Document best practices** (patterns that emerge)
15. **⏳ Update Memory Bank** (add BBC to working methods)
16. **⏳ Create tooling (if valuable)**
    - BB visualizer?
    - Dependency graph generator?
    - Test runner per BB?

---

## Success Criteria

**BBC Method is working when:**

1. ✅ Claude can work on large projects without getting lost
2. ✅ E2E issues are diagnosed and fixed systematically
3. ✅ Multiple BBs can be developed in parallel
4. ✅ Adding features doesn't break existing BBs
5. ✅ New developers (human or AI) can onboard quickly
6. ✅ Test failures point to specific BB
7. ✅ Refactoring is safe and localized

**Measured by:**
- Time to fix bugs (should decrease)
- Number of "collateral damage" breaks (should approach zero)
- Developer confidence (subjective but important)
- Test coverage per BB (should be high)
- Parallel work efficiency (multiple BBs simultaneously)

---

## References

- `BBC-INTERFACE-PATTERNS.md` - Interface patterns between BBs (INotifier, IRequester, etc.)
- Zerox.Ai.* projects - Case study for BBC application
- Memory Bank (`activeContext.md`) - Current project state

---

## Change Log

| Date | Change | Reason |
|------|--------|--------|
| 2026-01-19 | Initial draft | Capture BBC method discussion with user |
| 2026-01-19 | Added meta-cognitive analysis section | Explain why Claude doesn't naturally apply these principles |
| 2026-01-19 | Added BBC Commands/Skills structure | Define 5 commands: analyze, work, debug, integrate, refactor |
| 2026-01-19 | Added BBC Map artifact documentation | Complete templates for BBC-MAP.md and BB-definitions |
| 2026-01-19 | Added partial classes approach | User's brilliant idea for physical/logical alignment |
| 2026-01-19 | Updated open questions | Added questions about commands, partial classes, etc. |
| 2026-01-19 | Updated next steps | Reorganized with completed items and new priorities |
| 2026-01-19 | Created all 5 BBC command files | Implemented in `.claude/commands/` following existing pattern |
| 2026-01-19 | Created 3 BBC mindset files | Implemented in `.claude/commands/mind-sets/` as prerequisites |
| 2026-01-19 | Updated model selection for BBC commands | opus for complex tasks (analyze, debug, integrate, refactor), sonnet for focused work |

---

## Notes

**Quote from user (critical insight):**
> "BBC is not black box communication, BBC is black box composition/decomposition, that doc is proposal to describe a method, and I'm here to discuss about the method, using real project as example, so we can define BBC more precise and I can build skill for you, and we can adopt this technique and then apply TDDAB on every single BB, and even we can go in parallel as this"

**Key realization:**
- BBC is a METHOD, not an architecture
- It's about how WE WORK on projects
- Especially important for AI agents with context limitations
- Divide et impera (divide and conquer)

**This is our "lab notebook" - keep updating as we learn!**
