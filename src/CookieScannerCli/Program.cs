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

                // Check if it's a missing required field error
                if (ex.Message.Contains("was missing required properties") ||
                    ex.Message.Contains("'url'"))
                {
                    output.WriteError("MISSING_FIELD", "Invalid request: 'url' field is required.");
                }
                else
                {
                    output.WriteError("JSON_PARSE_ERROR", $"Invalid JSON input: {ex.Message}");
                }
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
