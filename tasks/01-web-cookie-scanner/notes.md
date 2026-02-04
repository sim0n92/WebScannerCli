# Feature: 01-web-cookie-scanner

## Requirements (from user)
- Implement Process Class Specification v1.0 in existing src/ project
- Key requirements from spec:
  - Input via stdin (single JSON)
  - Output via stdout (JSON Lines: progress, result, error)
  - Exit codes: 0=success, 1=error, 2=input error, 4=dependency error
  - Logging to /logs/events.log (NOT stdout)
  - Read LOG_LEVEL and EXECUTION_ID env vars
  - manifest.json with input/output schemas
  - Dockerfile for containerized execution

**Clarification from user:**
- Current code in src/ is just an EXAMPLE
- Goal: Make it run according to Process Class Spec v1.0
- Future features will define actual business logic
- THIS feature scope: Infrastructure/contract compliance only

## Analysis

### Current State
- **Project**: CookieScannerCli (.NET 9.0) + CookieScanner library
- **Dependency**: Microsoft.Playwright for browser automation
- **Stdin**: Reads JSON ✓
- **Basic exit codes**: 0/1 ✓

### Gaps vs Process Class Spec v1.0

| Item | Current | Required | Status |
|------|---------|----------|--------|
| manifest.json | missing | REQUIRED | ❌ |
| Dockerfile | missing | REQUIRED | ❌ |
| Output format | Raw ScanResult JSON | JSON Lines (progress/result/error) | ❌ |
| Progress messages | None | `{"type":"progress","percent":N}` | ❌ |
| Error messages | ScanResult.Error | `{"type":"error","code":".."}` | ❌ |
| Logging | stderr | /logs/events.log file | ❌ |
| LOG_LEVEL env | not read | Debug/Info/Warning/Error | ❌ |
| EXECUTION_ID env | not used | Available | ❌ |
| Exit codes | 0/1 | 0/1/2/4 (spec-compliant) | ⚠️ |
| --version flag | missing | optional | - |

### Files to Modify
1. **Program.cs** - Complete rewrite of I/O handling
2. **CookieScannerService.cs** - Add progress callback, change logging

### Files to Create
1. **manifest.json** - In src/ root
2. **Dockerfile** - In src/ root
3. **Infrastructure/Logger.cs** - File-based logging
4. **Infrastructure/ProcessOutput.cs** - JSON Lines output helpers
5. **Infrastructure/ExitCodes.cs** - Constants

## Proposed Solution
Approved by user. See plan.md for detailed implementation plan.

## Status
- [x] Requirements gathered
- [x] Code analyzed
- [x] Solution proposed
- [x] Plan created
- [x] Development done
- [x] Tested (37/37 tests passed + Docker real scan)
- [ ] Deployed
