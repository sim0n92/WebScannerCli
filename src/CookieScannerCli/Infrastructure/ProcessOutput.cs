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
