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
