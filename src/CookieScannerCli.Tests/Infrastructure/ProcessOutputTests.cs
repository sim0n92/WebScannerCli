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
