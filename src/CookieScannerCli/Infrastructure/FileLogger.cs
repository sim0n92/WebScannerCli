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
