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
