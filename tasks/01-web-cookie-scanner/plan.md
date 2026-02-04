# TDDAB Plan: Process Class Spec v1.0 Compliance

**Reviewed:** 2026-02-02 | **Status:** ✅ COMPLETED

## Overview
Make CookieScanner CLI 100% compliant with Process Class Specification v1.0.

## Prerequisites
- Create test project: `CookieScannerCli.Tests`
- Add FluentAssertions + xUnit

---

## TDDAB-0: Setup Test Project

### 0.1 Create Test Project

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli.Tests\CookieScannerCli.Tests.csproj`
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="FluentAssertions" Version="6.12.0" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.8.0" />
    <PackageReference Include="xunit" Version="2.6.2" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.5.4" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\CookieScannerCli\CookieScannerCli.csproj" />
  </ItemGroup>
</Project>
```

**Update:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli.sln`
Add test project to solution.

### 0.2 Verification
```bash
Use build-agent to build CookieScannerCli.Tests
→ Expected: ✅ CLEAN (0 errors, 0 warnings)
```

---

## TDDAB-1: Exit Codes

### 1.1 Tests First (These will FAIL initially)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli.Tests\Infrastructure\ExitCodesTests.cs`
```csharp
using CookieScannerCli.Infrastructure;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Infrastructure;

public class ExitCodesTests
{
    [Fact]
    public void Success_ShouldBeZero()
    {
        ExitCodes.Success.Should().Be(0);
    }

    [Fact]
    public void GenericError_ShouldBeOne()
    {
        ExitCodes.GenericError.Should().Be(1);
    }

    [Fact]
    public void InputError_ShouldBeTwo()
    {
        ExitCodes.InputError.Should().Be(2);
    }

    [Fact]
    public void DependencyError_ShouldBeFour()
    {
        ExitCodes.DependencyError.Should().Be(4);
    }
}
```

### 1.2 Implementation (Make tests PASS)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli\Infrastructure\ExitCodes.cs`
```csharp
namespace CookieScannerCli.Infrastructure;

public static class ExitCodes
{
    public const int Success = 0;
    public const int GenericError = 1;
    public const int InputError = 2;
    public const int DependencyError = 4;
}
```

### 1.3 Verification
```bash
Use build-agent to build CookieScannerCli.Tests
→ Expected: ✅ CLEAN (0 errors, 0 warnings)

Use test-agent to run tests for ExitCodesTests
→ Expected: ✅ ALL PASS (4 tests passed)
```

---

## TDDAB-2: ProcessOutput (JSON Lines)

### 2.1 Tests First (These will FAIL initially)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli.Tests\Infrastructure\ProcessOutputTests.cs`
```csharp
using System.Text.Json;
using CookieScannerCli.Infrastructure;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Infrastructure;

public class ProcessOutputTests
{
    [Fact]
    public void WriteProgress_ShouldOutputCorrectJsonLine()
    {
        // Arrange
        var writer = new StringWriter();
        var output = new ProcessOutput(writer);

        // Act
        output.WriteProgress(25, "Loading...");

        // Assert
        var json = writer.ToString().TrimEnd('\n');
        var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("type").GetString().Should().Be("progress");
        doc.RootElement.GetProperty("percent").GetInt32().Should().Be(25);
        doc.RootElement.GetProperty("message").GetString().Should().Be("Loading...");
    }

    [Fact]
    public void WriteProgress_WithNullPercent_ShouldOutputIndeterminate()
    {
        // Arrange
        var writer = new StringWriter();
        var output = new ProcessOutput(writer);

        // Act
        output.WriteProgress(null, "Waiting...");

        // Assert
        var json = writer.ToString().TrimEnd('\n');
        var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("type").GetString().Should().Be("progress");
        doc.RootElement.GetProperty("percent").ValueKind.Should().Be(JsonValueKind.Null);
        doc.RootElement.GetProperty("message").GetString().Should().Be("Waiting...");
    }

    [Fact]
    public void WriteResult_ShouldWrapDataInResultType()
    {
        // Arrange
        var writer = new StringWriter();
        var output = new ProcessOutput(writer);
        var data = new { filePath = "/output/file.txt", size = 1024 };

        // Act
        output.WriteResult(data);

        // Assert
        var json = writer.ToString().TrimEnd('\n');
        var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("type").GetString().Should().Be("result");
        doc.RootElement.GetProperty("data").GetProperty("filePath").GetString().Should().Be("/output/file.txt");
    }

    [Fact]
    public void WriteError_ShouldOutputErrorWithCode()
    {
        // Arrange
        var writer = new StringWriter();
        var output = new ProcessOutput(writer);

        // Act
        output.WriteError("INVALID_INPUT", "URL is required");

        // Assert
        var json = writer.ToString().TrimEnd('\n');
        var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("type").GetString().Should().Be("error");
        doc.RootElement.GetProperty("code").GetString().Should().Be("INVALID_INPUT");
        doc.RootElement.GetProperty("message").GetString().Should().Be("URL is required");
    }

    [Fact]
    public void WriteError_WithData_ShouldIncludeDataProperty()
    {
        // Arrange
        var writer = new StringWriter();
        var output = new ProcessOutput(writer);

        // Act
        output.WriteError("NOT_FOUND", "Report not found", new { reportId = 123 });

        // Assert
        var json = writer.ToString().TrimEnd('\n');
        var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("data").GetProperty("reportId").GetInt32().Should().Be(123);
    }

    [Fact]
    public void Output_ShouldEndWithNewline()
    {
        // Arrange
        var writer = new StringWriter();
        var output = new ProcessOutput(writer);

        // Act
        output.WriteProgress(50, "Test");

        // Assert
        writer.ToString().Should().EndWith("\n");
    }
}
```

### 2.2 Implementation (Make tests PASS)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli\Infrastructure\ProcessOutput.cs`
```csharp
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CookieScannerCli.Infrastructure;

public class ProcessOutput
{
    private readonly TextWriter _writer;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public ProcessOutput(TextWriter writer)
    {
        _writer = writer;
    }

    public void WriteProgress(int? percent, string? message = null)
    {
        var msg = new ProgressMessage
        {
            Type = "progress",
            Percent = percent,
            Message = message
        };
        WriteLine(msg);
    }

    public void WriteResult<T>(T data)
    {
        var msg = new ResultMessage<T>
        {
            Type = "result",
            Data = data
        };
        WriteLine(msg);
    }

    public void WriteError(string? code, string message, object? data = null)
    {
        var msg = new ErrorMessage
        {
            Type = "error",
            Code = code,
            Message = message,
            Data = data
        };
        WriteLine(msg);
    }

    private void WriteLine<T>(T message)
    {
        var json = JsonSerializer.Serialize(message, JsonOptions);
        _writer.WriteLine(json);
    }

    private class ProgressMessage
    {
        public required string Type { get; init; }

        // IMPORTANT: Always include percent field per Process Class Spec v1.0 section 4.3.2
        // Even when null (indeterminate progress), the field must be present
        [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
        public int? Percent { get; init; }

        public string? Message { get; init; }
    }

    private class ResultMessage<T>
    {
        public required string Type { get; init; }
        public required T Data { get; init; }
    }

    private class ErrorMessage
    {
        public required string Type { get; init; }
        public string? Code { get; init; }
        public required string Message { get; init; }
        public object? Data { get; init; }
    }
}
```

### 2.3 Verification
```bash
Use build-agent to build CookieScannerCli.Tests
→ Expected: ✅ CLEAN (0 errors, 0 warnings)

Use test-agent to run tests for ProcessOutputTests
→ Expected: ✅ ALL PASS (6 tests passed)
```

---

## TDDAB-3: FileLogger

### 3.1 Tests First (These will FAIL initially)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli.Tests\Infrastructure\FileLoggerTests.cs`
```csharp
using CookieScannerCli.Infrastructure;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests.Infrastructure;

public class FileLoggerTests
{
    [Theory]
    [InlineData("Debug", LogLevel.Debug, true)]
    [InlineData("Debug", LogLevel.Info, true)]
    [InlineData("Debug", LogLevel.Warning, true)]
    [InlineData("Debug", LogLevel.Error, true)]
    [InlineData("Info", LogLevel.Debug, false)]
    [InlineData("Info", LogLevel.Info, true)]
    [InlineData("Info", LogLevel.Warning, true)]
    [InlineData("Info", LogLevel.Error, true)]
    [InlineData("Warning", LogLevel.Debug, false)]
    [InlineData("Warning", LogLevel.Info, false)]
    [InlineData("Warning", LogLevel.Warning, true)]
    [InlineData("Warning", LogLevel.Error, true)]
    [InlineData("Error", LogLevel.Debug, false)]
    [InlineData("Error", LogLevel.Info, false)]
    [InlineData("Error", LogLevel.Warning, false)]
    [InlineData("Error", LogLevel.Error, true)]
    public void ShouldLog_RespectsLogLevel(string configuredLevel, LogLevel messageLevel, bool expected)
    {
        // Arrange
        var writer = new StringWriter();
        var logger = new FileLogger(writer, configuredLevel);

        // Act
        logger.Log(messageLevel, "Test message");

        // Assert
        var hasOutput = !string.IsNullOrEmpty(writer.ToString());
        hasOutput.Should().Be(expected);
    }

    [Fact]
    public void Log_ShouldFormatCorrectly()
    {
        // Arrange
        var writer = new StringWriter();
        var logger = new FileLogger(writer, "Debug");

        // Act
        logger.Log(LogLevel.Info, "Test message");

        // Assert
        var output = writer.ToString();
        output.Should().MatchRegex(@"\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} \[INF\] Test message");
    }

    [Fact]
    public void Log_WithData_ShouldIncludeJsonData()
    {
        // Arrange
        var writer = new StringWriter();
        var logger = new FileLogger(writer, "Debug");

        // Act
        logger.Log(LogLevel.Warning, "Skipped records", new { ids = new[] { 5, 12 } });

        // Assert
        var output = writer.ToString();
        output.Should().Contain("[WRN]");
        output.Should().Contain("Skipped records");
        output.Should().Contain("\"ids\":[5,12]");
    }

    [Theory]
    [InlineData(LogLevel.Debug, "DBG")]
    [InlineData(LogLevel.Info, "INF")]
    [InlineData(LogLevel.Warning, "WRN")]
    [InlineData(LogLevel.Error, "ERR")]
    public void Log_ShouldUseCorrectAbbreviation(LogLevel level, string expectedAbbrev)
    {
        // Arrange
        var writer = new StringWriter();
        var logger = new FileLogger(writer, "Debug");

        // Act
        logger.Log(level, "Test");

        // Assert
        writer.ToString().Should().Contain($"[{expectedAbbrev}]");
    }

    [Fact]
    public void ParseLogLevel_WithInvalidValue_DefaultsToInfo()
    {
        // Arrange
        var writer = new StringWriter();
        var logger = new FileLogger(writer, "InvalidLevel");

        // Act
        logger.Log(LogLevel.Info, "Test");
        logger.Log(LogLevel.Debug, "Debug test");

        // Assert
        var output = writer.ToString();
        output.Should().Contain("[INF] Test");
        output.Should().NotContain("Debug test"); // Debug filtered out at Info level
    }
}
```

### 3.2 Implementation (Make tests PASS)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli\Infrastructure\FileLogger.cs`
```csharp
using System.Text.Json;

namespace CookieScannerCli.Infrastructure;

public enum LogLevel
{
    Debug = 0,
    Info = 1,
    Warning = 2,
    Error = 3
}

public class FileLogger : IDisposable
{
    private readonly TextWriter _writer;
    private readonly LogLevel _minLevel;
    private readonly bool _ownsWriter;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public FileLogger(TextWriter writer, string logLevelEnv)
    {
        _writer = writer;
        _minLevel = ParseLogLevel(logLevelEnv);
        _ownsWriter = false;
    }

    public FileLogger(string filePath, string logLevelEnv)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        _writer = new StreamWriter(filePath, append: true) { AutoFlush = true };
        _minLevel = ParseLogLevel(logLevelEnv);
        _ownsWriter = true;
    }

    public void Log(LogLevel level, string message, object? data = null)
    {
        if (level < _minLevel) return;

        var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
        var abbrev = GetAbbreviation(level);

        var line = data != null
            ? $"{timestamp} [{abbrev}] {message} {JsonSerializer.Serialize(data, JsonOptions)}"
            : $"{timestamp} [{abbrev}] {message}";

        _writer.WriteLine(line);
    }

    public void Debug(string message, object? data = null) => Log(LogLevel.Debug, message, data);
    public void Info(string message, object? data = null) => Log(LogLevel.Info, message, data);
    public void Warning(string message, object? data = null) => Log(LogLevel.Warning, message, data);
    public void Error(string message, object? data = null) => Log(LogLevel.Error, message, data);

    private static LogLevel ParseLogLevel(string? value)
    {
        return value?.ToLowerInvariant() switch
        {
            "debug" => LogLevel.Debug,
            "info" => LogLevel.Info,
            "warning" => LogLevel.Warning,
            "error" => LogLevel.Error,
            _ => LogLevel.Info
        };
    }

    private static string GetAbbreviation(LogLevel level)
    {
        return level switch
        {
            LogLevel.Debug => "DBG",
            LogLevel.Info => "INF",
            LogLevel.Warning => "WRN",
            LogLevel.Error => "ERR",
            _ => "INF"
        };
    }

    public void Dispose()
    {
        if (_ownsWriter)
        {
            _writer.Dispose();
        }
    }
}
```

### 3.3 Verification
```bash
Use build-agent to build CookieScannerCli.Tests
→ Expected: ✅ CLEAN (0 errors, 0 warnings)

Use test-agent to run tests for FileLoggerTests
→ Expected: ✅ ALL PASS (23 tests passed)
```

---

## TDDAB-4: Rewrite Program.cs

### 4.1 Tests First (These will FAIL initially)

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli.Tests\ProgramIntegrationTests.cs`
```csharp
using System.Text.Json;
using CookieScannerCli.Infrastructure;
using FluentAssertions;
using Xunit;

namespace CookieScannerCli.Tests;

public class ProgramIntegrationTests
{
    [Fact]
    public async Task Run_WithEmptyInput_ShouldReturnInputError()
    {
        // Arrange
        var stdin = new StringReader("");
        var stdout = new StringWriter();
        var logWriter = new StringWriter();

        // Act
        var exitCode = await Program.RunAsync(stdin, stdout, logWriter, "Info");

        // Assert
        exitCode.Should().Be(ExitCodes.InputError);
        var output = stdout.ToString();
        output.Should().Contain("\"type\":\"error\"");
        output.Should().Contain("INVALID_INPUT");
    }

    [Fact]
    public async Task Run_WithInvalidJson_ShouldReturnInputError()
    {
        // Arrange
        var stdin = new StringReader("not valid json");
        var stdout = new StringWriter();
        var logWriter = new StringWriter();

        // Act
        var exitCode = await Program.RunAsync(stdin, stdout, logWriter, "Info");

        // Assert
        exitCode.Should().Be(ExitCodes.InputError);
        var output = stdout.ToString();
        output.Should().Contain("\"type\":\"error\"");
        output.Should().Contain("JSON_PARSE_ERROR");
    }

    [Fact]
    public async Task Run_WithMissingUrl_ShouldReturnInputError()
    {
        // Arrange
        var stdin = new StringReader("{}");
        var stdout = new StringWriter();
        var logWriter = new StringWriter();

        // Act
        var exitCode = await Program.RunAsync(stdin, stdout, logWriter, "Info");

        // Assert
        exitCode.Should().Be(ExitCodes.InputError);
        var output = stdout.ToString();
        output.Should().Contain("\"type\":\"error\"");
        output.Should().Contain("MISSING_FIELD");
    }

    [Fact]
    public async Task Run_WithInvalidUrl_ShouldReturnInputError()
    {
        // Arrange
        var stdin = new StringReader("{\"url\":\"not-a-url\"}");
        var stdout = new StringWriter();
        var logWriter = new StringWriter();

        // Act
        var exitCode = await Program.RunAsync(stdin, stdout, logWriter, "Info");

        // Assert
        exitCode.Should().Be(ExitCodes.InputError);
        var output = stdout.ToString();
        output.Should().Contain("\"type\":\"error\"");
        output.Should().Contain("INVALID_URL");
    }
}
```

### 4.2 Implementation (Make tests PASS)

**Replace:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScannerCli\Program.cs`
```csharp
using System.Text.Json;
using CookieScanner.Models;
using CookieScanner.Services;
using CookieScannerCli.Infrastructure;

namespace CookieScannerCli;

public class Program
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static async Task<int> Main(string[] args)
    {
        // Handle --version flag (optional per spec)
        if (args.Length > 0 && args[0] == "--version")
        {
            Console.WriteLine("1.0.0");
            return 0;
        }

        var logLevel = Environment.GetEnvironmentVariable("LOG_LEVEL") ?? "Info";
        var logPath = "/logs/events.log";

        // Use file logger if /logs exists, otherwise use null writer
        using var logger = Directory.Exists("/logs")
            ? new FileLogger(logPath, logLevel)
            : new FileLogger(TextWriter.Null, logLevel);

        return await RunAsync(Console.In, Console.Out, TextWriter.Null, logLevel, logger);
    }

    public static async Task<int> RunAsync(
        TextReader stdin,
        TextWriter stdout,
        TextWriter logWriter,
        string logLevel,
        FileLogger? logger = null)
    {
        var output = new ProcessOutput(stdout);
        logger ??= new FileLogger(logWriter, logLevel);

        try
        {
            logger.Info("Starting process...");

            // Read input from stdin
            var inputJson = await stdin.ReadToEndAsync();

            if (string.IsNullOrWhiteSpace(inputJson))
            {
                logger.Error("No input provided");
                output.WriteError("INVALID_INPUT", "No input provided. Please provide JSON via stdin.");
                return ExitCodes.InputError;
            }

            // Parse JSON
            ScanRequest? request;
            try
            {
                request = JsonSerializer.Deserialize<ScanRequest>(inputJson, JsonOptions);
            }
            catch (JsonException ex)
            {
                logger.Error("JSON parse error", new { error = ex.Message });
                output.WriteError("JSON_PARSE_ERROR", $"Invalid JSON input: {ex.Message}");
                return ExitCodes.InputError;
            }

            // Validate request
            if (request == null || string.IsNullOrWhiteSpace(request.Url))
            {
                logger.Error("Missing required field: url");
                output.WriteError("MISSING_FIELD", "Invalid request: 'url' field is required.");
                return ExitCodes.InputError;
            }

            if (!Uri.TryCreate(request.Url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != "http" && uri.Scheme != "https"))
            {
                logger.Error("Invalid URL format", new { url = request.Url });
                output.WriteError("INVALID_URL", "Invalid URL format. Must be an absolute HTTP/HTTPS URL.");
                return ExitCodes.InputError;
            }

            // Perform scan with progress reporting
            output.WriteProgress(0, "Starting...");
            logger.Info("Starting scan", new { url = request.Url });

            await using var scanner = new CookieScannerService();

            // Progress callback
            var progress = new Progress<(int percent, string message)>(p =>
            {
                output.WriteProgress(p.percent, p.message);
                logger.Debug($"Progress: {p.percent}% - {p.message}");
            });

            var result = await scanner.ScanAsync(request, progress);

            if (result.Error != null)
            {
                logger.Error("Scan failed", new { error = result.Error });
                output.WriteError("SCAN_ERROR", result.Error);
                return ExitCodes.DependencyError;
            }

            output.WriteProgress(100, "Done");
            logger.Info("Scan completed successfully");

            output.WriteResult(result);
            return ExitCodes.Success;
        }
        catch (Exception ex)
        {
            logger.Error("Unexpected error", new { error = ex.Message, stackTrace = ex.StackTrace });
            output.WriteError("UNEXPECTED_ERROR", $"Unexpected error: {ex.Message}");
            return ExitCodes.GenericError;
        }
    }
}
```

### 4.3 Verification
```bash
Use build-agent to build CookieScannerCli.Tests
→ Expected: ✅ CLEAN (0 errors, 0 warnings)

Use test-agent to run tests for ProgramIntegrationTests
→ Expected: ✅ ALL PASS (4 tests passed)
```

---

## TDDAB-5: Add Progress Callbacks to CookieScannerService

### 5.1 Implementation (Modify existing service)

**Replace:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\CookieScanner\Services\CookieScannerService.cs`
```csharp
using CookieScanner.Models;
using Microsoft.Playwright;

namespace CookieScanner.Services;

public class CookieScannerService : IAsyncDisposable
{
    private readonly CookieCategorizer _categorizer = new();
    private readonly ConsentDetector _consentDetector = new();
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public async Task<ScanResult> ScanAsync(ScanRequest request, IProgress<(int percent, string message)>? progress = null)
    {
        var result = new ScanResult
        {
            Url = request.Url,
            ScanDate = DateTime.UtcNow
        };

        try
        {
            progress?.Report((10, "Validating input..."));

            if (!Uri.TryCreate(request.Url, UriKind.Absolute, out var uri))
            {
                result.Error = "Invalid URL format";
                return result;
            }

            progress?.Report((20, "Starting browser..."));
            await InitializeBrowserAsync();

            var context = await _browser!.NewContextAsync(new BrowserNewContextOptions
            {
                UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36"
            });

            var page = await context.NewPageAsync();

            // Set up script tracking
            var scriptTracker = new ScriptTracker();
            page.Request += (_, req) => scriptTracker.TrackRequest(req);

            // Phase 1: Get cookies and scripts before any interaction
            progress?.Report((30, $"Loading {request.Url}..."));
            await page.GotoAsync(request.Url, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = 15000
            });

            await page.WaitForTimeoutAsync(1500);

            result.CookiesBeforeConsent = await GetCookiesAsync(context, uri.Host);
            result.ScriptsBeforeConsent = scriptTracker.GetTrackedScripts();

            // Detect Google Consent Mode
            progress?.Report((40, "Detecting Google Consent Mode..."));
            result.GoogleConsentMode = await ScriptTracker.DetectGoogleConsentModeAsync(page);

            // Phase 2: Detect consent banner
            progress?.Report((50, "Detecting consent banner..."));
            var bannerInfo = await _consentDetector.DetectAsync(page);
            result.HasConsentBanner = bannerInfo.Detected;
            result.ConsentBanner = bannerInfo;

            if (bannerInfo.Detected)
            {
                // Phase 3: Accept all cookies
                progress?.Report((70, "Clicking accept..."));
                scriptTracker.Clear();
                var accepted = await _consentDetector.TryAcceptAsync(page);
                if (accepted)
                {
                    await page.WaitForTimeoutAsync(1500);
                    result.CookiesAfterAccept = await GetCookiesAsync(context, uri.Host);
                    result.ScriptsAfterAccept = scriptTracker.GetTrackedScripts();
                }

                // Phase 4: Reject and get cookies after rejection
                progress?.Report((85, "Reloading for reject test..."));
                await context.ClearCookiesAsync();
                await page.GotoAsync(request.Url, new PageGotoOptions
                {
                    WaitUntil = WaitUntilState.DOMContentLoaded,
                    Timeout = 15000
                });
                await page.WaitForTimeoutAsync(1500);

                var rejected = await _consentDetector.TryRejectAsync(page);
                if (rejected)
                {
                    await page.WaitForTimeoutAsync(1500);
                    result.CookiesAfterReject = await GetCookiesAsync(context, uri.Host);
                }

                bannerInfo.BlocksBeforeConsent = DetermineBlocksCorrectly(
                    result.CookiesBeforeConsent,
                    result.CookiesAfterAccept,
                    result.ScriptsBeforeConsent,
                    result.ScriptsAfterAccept);
            }
            else
            {
                result.CookiesAfterAccept = result.CookiesBeforeConsent;
                result.CookiesAfterReject = result.CookiesBeforeConsent;
                result.ScriptsAfterAccept = result.ScriptsBeforeConsent;
            }

            progress?.Report((95, "Calculating summary..."));
            result.Summary = CalculateSummary(result);

            await context.CloseAsync();
        }
        catch (Exception ex)
        {
            result.Error = ex.Message;
        }

        return result;
    }

    private async Task InitializeBrowserAsync()
    {
        if (_playwright == null)
        {
            _playwright = await Playwright.CreateAsync();
        }

        if (_browser == null)
        {
            _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = true
            });
        }
    }

    private async Task<List<CookieInfo>> GetCookiesAsync(IBrowserContext context, string mainHost)
    {
        var playwrightCookies = await context.CookiesAsync();
        var result = new List<CookieInfo>();

        foreach (var cookie in playwrightCookies)
        {
            var category = _categorizer.Categorize(cookie.Name, cookie.Domain);
            var isFirstParty = IsFirstPartyCookie(cookie.Domain, mainHost);

            result.Add(new CookieInfo
            {
                Name = cookie.Name,
                Value = cookie.Value,
                Domain = cookie.Domain,
                Path = cookie.Path,
                Expires = cookie.Expires > 0
                    ? DateTimeOffset.FromUnixTimeSeconds((long)cookie.Expires).UtcDateTime
                    : null,
                HttpOnly = cookie.HttpOnly,
                Secure = cookie.Secure,
                SameSite = cookie.SameSite.ToString(),
                Category = _categorizer.GetCategoryString(category),
                IsFirstParty = isFirstParty
            });
        }

        return result;
    }

    private static bool IsFirstPartyCookie(string cookieDomain, string mainHost)
    {
        var cleanCookieDomain = cookieDomain.TrimStart('.');
        var cleanMainHost = mainHost.TrimStart('.');

        return cleanMainHost.Equals(cleanCookieDomain, StringComparison.OrdinalIgnoreCase) ||
               cleanMainHost.EndsWith("." + cleanCookieDomain, StringComparison.OrdinalIgnoreCase) ||
               cleanCookieDomain.EndsWith("." + cleanMainHost, StringComparison.OrdinalIgnoreCase);
    }

    private static bool DetermineBlocksCorrectly(
        List<CookieInfo> beforeConsent,
        List<CookieInfo> afterAccept,
        List<ScriptInfo> scriptsBefore,
        List<ScriptInfo> scriptsAfter)
    {
        var nonEssentialCookiesBefore = beforeConsent.Count(c => c.Category is "analytics" or "marketing");
        var nonEssentialCookiesAfter = afterAccept.Count(c => c.Category is "analytics" or "marketing");

        var trackingScriptsBefore = scriptsBefore.Count(s => s.Category is "analytics" or "marketing");
        var trackingScriptsAfter = scriptsAfter.Count(s => s.Category is "analytics" or "marketing");

        // Banner blocks correctly if there are more tracking resources after accept
        var cookiesBlocked = nonEssentialCookiesBefore < nonEssentialCookiesAfter || nonEssentialCookiesBefore == 0;
        var scriptsBlocked = trackingScriptsBefore < trackingScriptsAfter || trackingScriptsBefore == 0;

        return cookiesBlocked || scriptsBlocked;
    }

    private ScanSummary CalculateSummary(ScanResult result)
    {
        var allCookies = result.CookiesAfterAccept.Count > 0
            ? result.CookiesAfterAccept
            : result.CookiesBeforeConsent;

        var summary = new ScanSummary
        {
            TotalCookies = allCookies.Count,
            Necessary = allCookies.Count(c => c.Category == "necessary"),
            Preferences = allCookies.Count(c => c.Category == "preferences"),
            Analytics = allCookies.Count(c => c.Category == "analytics"),
            Marketing = allCookies.Count(c => c.Category == "marketing"),
            Unknown = allCookies.Count(c => c.Category == "unknown"),
        };

        if (result.HasConsentBanner)
        {
            summary.BlocksCorrectly = result.ConsentBanner?.BlocksBeforeConsent ?? false;
        }

        return summary;
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser != null)
        {
            await _browser.CloseAsync();
            _browser = null;
        }

        _playwright?.Dispose();
        _playwright = null;
    }
}
```

### 5.2 Verification
```bash
Use build-agent to build CookieScanner
→ Expected: ✅ CLEAN (0 errors, 0 warnings)
```

---

## TDDAB-6: Create manifest.json

### 6.1 Implementation

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\manifest.json`
```json
{
  "$schema": "https://example.com/process-class-manifest-v1.schema.json",
  "specVersion": "1.0",
  "type": "stdin",
  "name": "cookie-scanner",
  "version": "1.0.0",
  "description": "Scans websites for cookies and consent banners",
  "author": "FancySoft",
  "input": {
    "type": "object",
    "properties": {
      "url": {
        "type": "string",
        "format": "uri",
        "description": "URL of the website to scan"
      }
    },
    "required": ["url"]
  },
  "output": {
    "type": "object",
    "properties": {
      "url": { "type": "string" },
      "scanDate": { "type": "string", "format": "date-time" },
      "hasConsentBanner": { "type": "boolean" },
      "consentBanner": { "type": "object" },
      "cookiesBeforeConsent": { "type": "array" },
      "cookiesAfterAccept": { "type": "array" },
      "cookiesAfterReject": { "type": "array" },
      "scriptsBeforeConsent": { "type": "array" },
      "scriptsAfterAccept": { "type": "array" },
      "googleConsentMode": { "type": "object" },
      "summary": { "type": "object" }
    }
  },
  "execution": {
    "timeout": 120,
    "memoryLimit": "1Gi",
    "cpuLimit": "2"
  }
}
```

### 6.2 Verification
```bash
# Validate JSON is valid
cat src/manifest.json | jq .
→ Expected: Valid JSON output
```

---

## TDDAB-7: Create Dockerfile

### 7.1 Implementation

**Create:** `C:\programming\fancysoft\scripts\ProcessExecutor\src\Dockerfile`
```dockerfile
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy project files
COPY CookieScannerCli.sln .
COPY CookieScanner/CookieScanner.csproj CookieScanner/
COPY CookieScannerCli/CookieScannerCli.csproj CookieScannerCli/

# Restore dependencies
RUN dotnet restore

# Copy source code
COPY . .

# Build and publish
RUN dotnet publish CookieScannerCli/CookieScannerCli.csproj -c Release -o /app/publish

# Runtime stage - use Playwright's official .NET image with browsers pre-installed
FROM mcr.microsoft.com/playwright/dotnet:v1.49.0-noble AS runtime
WORKDIR /app

# Copy published app
COPY --from=build /app/publish .

# Install Playwright browsers using the dotnet tool
# The Playwright NuGet package includes a CLI that gets copied to the publish folder
RUN dotnet tool install --global Microsoft.Playwright.CLI && \
    /root/.dotnet/tools/playwright install chromium --with-deps

# Create logs directory (per Process Class Spec)
RUN mkdir -p /logs

# Set entrypoint - reads from stdin
ENTRYPOINT ["dotnet", "CookieScannerCli.dll"]
```

### 7.2 Verification
```bash
# Build Docker image
cd src && docker build -t cookie-scanner:1.0.0 .
→ Expected: Build completes successfully

# Test with sample input
echo '{"url":"https://example.com"}' | docker run -i -v /tmp/logs:/logs cookie-scanner:1.0.0
→ Expected: JSON Lines output with progress and result
```

---

## Execution Order

1. **TDDAB-0**: Setup test project (prerequisite)
2. **TDDAB-1**: ExitCodes (simple, no dependencies)
3. **TDDAB-2**: ProcessOutput (depends on nothing)
4. **TDDAB-3**: FileLogger (depends on nothing)
5. **TDDAB-4**: Program.cs rewrite (depends on 1, 2, 3)
6. **TDDAB-5**: CookieScannerService progress (depends on 4 for interface)
7. **TDDAB-6**: manifest.json (no code dependencies)
8. **TDDAB-7**: Dockerfile (depends on all code being done)

## Final Validation

After all TDDABs complete:
```bash
# Full test suite
Use test-agent to run all tests
→ Expected: ✅ ALL PASS

# Build Docker and test end-to-end
docker build -t cookie-scanner:1.0.0 src/
echo '{"url":"https://example.com"}' | docker run -i -v /tmp/logs:/logs -e LOG_LEVEL=Debug cookie-scanner:1.0.0

# Verify output format matches spec
→ Should see: {"type":"progress",...}
→ Should see: {"type":"result","data":{...}}
→ Exit code should be 0
```
