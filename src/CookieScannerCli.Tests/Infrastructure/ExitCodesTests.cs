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
