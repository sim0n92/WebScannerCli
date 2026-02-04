# Process Class Specification v1.0

> **Purpose**: This document defines the contract that every "Process Class" must follow to be executable by the system. It is intended for both human developers and AI agents.

> **Class Type**: This specification defines the **`stdin`** class type. Future versions may introduce additional types (e.g., `http`, `grpc`, `queue`).

---

## 1. Definition

A **Process Class** (type: `stdin`) is a containerized program that:
- Receives input via **stdin** (JSON)
- Emits output via **stdout** (JSON Lines)
- Terminates with **exit code** (0 = success, ≠0 = error)

---

## 2. Repository Structure

```
<process-class-name>/
├── manifest.json           # REQUIRED - Metadata and schema
├── Dockerfile              # REQUIRED - Production image build
├── Dockerfile.test         # OPTIONAL - Test image build
├── README.md               # REQUIRED - Documentation
├── src/                    # Source code
│   └── ...
└── tests/                  # Tests
    └── ...
```

---

## 3. Manifest.json

### 3.1 Complete Schema

```json
{
  "$schema": "https://example.com/process-class-manifest-v1.schema.json",
  "specVersion": "1.0",
  "type": "stdin",
  "name": "report-generator",
  "version": "1.2.0",
  "description": "Generates PDF reports from structured data",
  "author": "Team Name",
  "repository": "https://github.com/org/report-generator",

  "input": {
    "type": "object",
    "properties": {
      "reportId": {
        "type": "integer",
        "description": "ID of the report to generate"
      },
      "format": {
        "type": "string",
        "enum": ["pdf", "xlsx", "html"],
        "default": "pdf",
        "description": "Output format"
      },
      "options": {
        "type": "object",
        "properties": {
          "includeCharts": { "type": "boolean", "default": true },
          "language": { "type": "string", "default": "en" }
        }
      }
    },
    "required": ["reportId"]
  },

  "output": {
    "type": "object",
    "properties": {
      "filePath": { "type": "string" },
      "fileSize": { "type": "integer" },
      "generatedAt": { "type": "string", "format": "date-time" }
    }
  },

  "execution": {
    "timeout": 300,
    "memoryLimit": "512Mi",
    "cpuLimit": "1"
  }
}
```

### 3.2 Required Fields

| Field | Type | Description |
|-------|------|-------------|
| `specVersion` | string | Always `"1.0"` |
| `name` | string | Unique name, kebab-case, `[a-z0-9-]+` |
| `version` | string | SemVer (MAJOR.MINOR.PATCH) |
| `description` | string | Short description (max 200 chars) |
| `input` | object | JSON Schema for input parameters |
| `type` | string | Class type: `"stdin"` (default). Future: `http`, `grpc`, `queue` |

### 3.3 Optional Fields

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `author` | string | - | Author/team |
| `repository` | string | - | Repository URL |
| `output` | object | - | JSON Schema for result |
| `execution.timeout` | integer | 300 | Timeout in seconds |
| `execution.memoryLimit` | string | "256Mi" | Memory limit |
| `execution.cpuLimit` | string | "0.5" | CPU limit |

---

## 4. I/O Interface

### 4.1 Input (stdin)

The process receives **a single JSON** on stdin, then stdin is closed.

```json
{
  "reportId": 123,
  "format": "pdf",
  "options": {
    "includeCharts": true,
    "language": "it"
  }
}
```

**Rules:**
- Valid JSON document, UTF-8 encoded
- Conforms to schema defined in `manifest.json#input`
- Whitespace and newlines are allowed within JSON
- stdin is closed immediately after sending

### 4.2 Output (stdout) - JSON Lines

The process emits **one JSON line per message** on stdout.

**Rules:**
- Each line is valid JSON
- Each line ends with `\n`
- No non-JSON output on stdout

### 4.3 Message Types (stdout)

**stdout is ONLY for client-facing messages: progress, result, and error.**

Diagnostic logs go to file (see Section 4.5).

#### 4.3.1 Progress (with percentage)

```json
{"type":"progress","percent":25,"message":"Loading data..."}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `type` | `"progress"` | ✓ | Message type |
| `percent` | integer | ✓ | 0-100 |
| `message` | string | ✗ | Status description |

#### 4.3.2 Progress (indeterminate)

For processes without known percentage:

```json
{"type":"progress","percent":null,"message":"Waiting for external service..."}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `type` | `"progress"` | ✓ | Message type |
| `percent` | `null` | ✓ | Indicates indeterminate progress |
| `message` | string | ✓ | Status description (required when percent=null) |

#### 4.3.3 Result (success)

**MUST be emitted ONCE, as the LAST message before exit.**

```json
{"type":"result","data":{"filePath":"/output/report.pdf","fileSize":102400}}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `type` | `"result"` | ✓ | Message type |
| `data` | object | ✓ | Result payload |

#### 4.3.4 Error (managed error)

Alternative to `result` for managed errors:

```json
{"type":"error","code":"INVALID_INPUT","message":"Report ID not found","data":{"reportId":123}}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `type` | `"error"` | ✓ | Message type |
| `code` | string | ✗ | Error code (for programmatic handling) |
| `message` | string | ✓ | Error description |
| `data` | object | ✗ | Additional details |

### 4.4 Stderr

**stderr** is reserved for:
- Unhandled errors
- Stack traces
- Runtime debug output

The system captures stderr and saves it as error information.

### 4.5 Logging (File)

**Diagnostic logs MUST be written to file, NOT stdout.**

#### 4.5.1 Log Path

| Item | Value |
|------|-------|
| Directory | `/logs` (mounted by wrapper) |
| Filename | `events.log` |
| Full path | `/logs/events.log` |

#### 4.5.2 Environment Variables

**System-provided variables (always available):**

| Variable | Values | Default | Description |
|----------|--------|---------|-------------|
| `LOG_LEVEL` | `Debug`, `Info`, `Warning`, `Error` | `Info` | Logging verbosity |
| `EXECUTION_ID` | UUID string | - | Unique execution identifier |

The process MUST read `LOG_LEVEL` and configure logging accordingly.

**Custom environment variables:**

Processes MAY require additional environment variables. These should be documented in `README.md` and will be passed by the wrapper at execution time.

> **Note:** Secrets and sensitive values should use environment variables, NOT stdin parameters.

#### 4.5.3 Log Format

Structured format (Serilog-style recommended):

```
2026-02-02 10:30:00.123 [INF] Starting process...
2026-02-02 10:30:01.456 [DBG] Found 150 records in database
2026-02-02 10:30:02.789 [WRN] Skipped 3 invalid records {"ids":[5,12,89]}
2026-02-02 10:30:03.012 [ERR] Connection timeout {"host":"db.example.com"}
```

| Level | Abbrev | Use case |
|-------|--------|----------|
| Debug | `DBG` | Detailed diagnostic info |
| Info | `INF` | General operational info |
| Warning | `WRN` | Potential issues, non-fatal |
| Error | `ERR` | Errors that don't stop execution |

#### 4.5.4 Wrapper Responsibility

The wrapper mounts the log directory:

```bash
docker run -i \
  -v /host/executions/{id}/logs:/logs \
  -e LOG_LEVEL=Info \
  myprocess:latest < input.json
```

After execution, logs are available at `/host/executions/{id}/logs/events.log`.

### 4.6 Network Access

| Policy | Value |
|--------|-------|
| Outbound | **Allowed** by default |
| Inbound | **Blocked** (no ports exposed) |
| DNS | Available |

Processes may make HTTP/HTTPS requests to external services. Network restrictions may be applied per-class via wrapper configuration.

> **Note:** Processes should handle network failures gracefully and emit `type:error` with exit code `4` for dependency errors.

### 4.7 Exit Code

| Exit Code | Meaning | Conditions |
|-----------|---------|------------|
| `0` | Success | MUST have emitted `type:result` as last message |
| `1` | Generic error | SHOULD emit `type:error` before exit |
| `2` | Input error | Invalid input, SHOULD emit `type:error` |
| `3` | Timeout error | Process killed by wrapper (not by process itself) |
| `4` | Dependency error | External service unavailable, SHOULD emit `type:error` |
| `5-127` | Reserved | For future use |
| `137` | OOM killed | Process exceeded memory limit (killed by Docker) |

**Exit Code Rules:**
- Exit `0` is ONLY valid if `type:result` was emitted
- Exit `≠0` SHOULD be preceded by `type:error` message (for managed errors)
- Exit `≠0` without `type:error` indicates unhandled crash (check stderr)

---

## 5. Dockerfile

### 5.1 Dockerfile (Production)

**Requirements:**
- Lightweight base image (alpine, distroless, etc.)
- `ENTRYPOINT` that starts the process
- Must not require CLI arguments (everything via stdin)
- May optionally support `--version` flag (see Section 6.2)
- Must read from stdin and write to stdout/stderr
- Working directory: `/app` (recommended)
- Character encoding: UTF-8 for all I/O (stdin, stdout, stderr, logs)

**Example:**

```dockerfile
FROM mcr.microsoft.com/dotnet/runtime:10.0-alpine AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# IMPORTANT: Process reads from stdin
ENTRYPOINT ["dotnet", "MyProcess.dll"]
```

### 5.2 Dockerfile.test (Testing)

**Requirements:**
- Runs automated tests
- Exit code 0 = all tests pass
- Exit code ≠0 = at least one test fails

**Example:**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS test
WORKDIR /app
COPY . .
RUN dotnet restore
ENTRYPOINT ["dotnet", "test", "--no-build", "--verbosity", "normal"]
```

---

## 6. Versioning

### 6.1 SemVer Rules

- **MAJOR**: Breaking change in input/output schema
- **MINOR**: New features, backward compatible
- **PATCH**: Bug fixes, no interface changes

### 6.2 Version Verification

The version is verified through `manifest.json#version`. The system reads this file during registration.

**Optional:** The process MAY support a `--version` flag for manual verification:

```bash
docker run myprocess:latest --version
# Output: 1.2.0
```

If implemented, this version MUST match `manifest.json#version`.

> **Note:** The `--version` flag is the ONLY permitted CLI argument. Normal execution MUST NOT require any arguments.

---

## 7. Complete Example

### 7.1 Successful Execution Session

```bash
# Run with log volume mounted
$ echo '{"reportId":123,"format":"pdf"}' | docker run -i \
    -v /tmp/logs:/logs \
    -e LOG_LEVEL=Info \
    myprocess:latest

# stdout (client-facing):
{"type":"progress","percent":0,"message":"Starting..."}
{"type":"progress","percent":10,"message":"Validating input..."}
{"type":"progress","percent":20,"message":"Connecting to database..."}
{"type":"progress","percent":50,"message":"Generating report..."}
{"type":"progress","percent":90,"message":"Saving file..."}
{"type":"progress","percent":100,"message":"Done"}
{"type":"result","data":{"filePath":"/output/report.pdf","fileSize":102400,"recordCount":147}}

$ echo $?
0

# /tmp/logs/events.log (diagnostic):
2026-02-02 10:30:00.123 [INF] Starting process...
2026-02-02 10:30:01.456 [INF] Found 150 records in database
2026-02-02 10:30:02.789 [WRN] Skipped 3 invalid records {"ids":[5,12,89]}
2026-02-02 10:30:03.012 [INF] Report generated successfully
```

### 7.2 Error Session

```bash
$ echo '{"reportId":999}' | docker run -i \
    -v /tmp/logs:/logs \
    -e LOG_LEVEL=Debug \
    myprocess:latest

# stdout:
{"type":"progress","percent":0,"message":"Starting..."}
{"type":"progress","percent":10,"message":"Validating input..."}
{"type":"error","code":"NOT_FOUND","message":"Report with ID 999 does not exist"}

$ echo $?
1

# /tmp/logs/events.log:
2026-02-02 10:30:00.123 [INF] Starting process...
2026-02-02 10:30:01.456 [DBG] Querying database for reportId=999
2026-02-02 10:30:02.789 [ERR] Report not found {"reportId":999}
```

---

## 8. Validation

### 8.1 Pre-Registration Checklist

Before registering a Process Class, verify:

**Manifest:**
- [ ] `manifest.json` present and valid
- [ ] `specVersion` is `"1.0"`
- [ ] `name` is kebab-case `[a-z0-9-]+`
- [ ] `version` is valid SemVer
- [ ] `input` schema is valid JSON Schema

**Docker:**
- [ ] `Dockerfile` present and buildable
- [ ] (Optional) `--version` returns correct version matching manifest

**I/O:**
- [ ] Process reads JSON from stdin
- [ ] Process emits JSON Lines on stdout (progress, result, error only)
- [ ] NO log messages on stdout
- [ ] Exit code 0 only with `type:result`

**Logging:**
- [ ] Logs written to `/logs/events.log`
- [ ] Respects `LOG_LEVEL` environment variable
- [ ] Works with Debug, Info, Warning, Error levels

**Tests:**
- [ ] Tests pass (if `Dockerfile.test` present)

### 8.2 Validation Commands

```bash
# Validate manifest
process-system validate manifest.json

# Build and test
process-system build .
process-system test .

# Test execution
echo '{"param":"value"}' | process-system run . --dry-run
```

---

## 9. Appendix: Manifest JSON Schema

```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "$id": "https://example.com/process-class-manifest-v1.schema.json",
  "title": "Process Class Manifest",
  "type": "object",
  "required": ["specVersion", "name", "version", "description", "input"],
  "properties": {
    "specVersion": {
      "type": "string",
      "const": "1.0"
    },
    "type": {
      "type": "string",
      "enum": ["stdin"],
      "default": "stdin",
      "description": "Class type. Currently only 'stdin' supported."
    },
    "name": {
      "type": "string",
      "pattern": "^[a-z0-9-]+$",
      "minLength": 2,
      "maxLength": 64
    },
    "version": {
      "type": "string",
      "pattern": "^\\d+\\.\\d+\\.\\d+$"
    },
    "description": {
      "type": "string",
      "maxLength": 200
    },
    "author": {
      "type": "string"
    },
    "repository": {
      "type": "string",
      "format": "uri"
    },
    "input": {
      "$ref": "http://json-schema.org/draft-07/schema#"
    },
    "output": {
      "$ref": "http://json-schema.org/draft-07/schema#"
    },
    "execution": {
      "type": "object",
      "properties": {
        "timeout": {
          "type": "integer",
          "minimum": 1,
          "maximum": 86400,
          "default": 300
        },
        "memoryLimit": {
          "type": "string",
          "pattern": "^\\d+(Mi|Gi)$",
          "default": "256Mi"
        },
        "cpuLimit": {
          "type": "string",
          "pattern": "^\\d+(\\.\\d+)?$",
          "default": "0.5"
        }
      }
    }
  }
}
```

---

## 10. Changelog

| Version | Date | Changes |
|---------|------|---------|
| 1.0.2 | 2026-02-02 | Added: Class type concept (`stdin`), future extensibility note |
| 1.0.1 | 2026-02-02 | Fixed: JSON schema trailing comma, stdout contract clarification (progress+result+error), --version made optional, exit code rules clarified, input JSON whitespace allowed, working directory specified |
| 1.0 | 2026-02-02 | Initial version |
