namespace Atc.CodingRules.Updater.Tests;

/// <summary>
/// When the start-up banner and update check are written: only to a terminal, and never for output
/// a program reads (<c>--json</c>) or for the version.
/// </summary>
public sealed class ProgramTests
{
    [Theory]
    [InlineData]
    [InlineData(".")]
    [InlineData("run", "-p", ".")]
    [InlineData("sanity-check", "-p", ".")]
    [InlineData("cpm", "validate", "-p", ".")]
    [InlineData("options-file", "create", "-p", ".")]
    [InlineData("-h")]
    public void ShouldWriteStartupHeader_Terminal_IsTrue(params string[] args)
    {
        // Act
        var result = Program.ShouldWriteStartupHeader(args, isOutputRedirected: false);

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData]
    [InlineData("run", "-p", ".")]
    [InlineData("sanity-check", "-p", ".")]
    public void ShouldWriteStartupHeader_RedirectedOutput_IsFalse(
        params string[] args)
    {
        // Act
        var result = Program.ShouldWriteStartupHeader(args, isOutputRedirected: true);

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("run", "-p", ".", "--json")]
    [InlineData("sanity-check", "-p", ".", "--json=true")]
    [InlineData("cpm", "validate", "-p", ".", "--json:true")]
    [InlineData("analyzer-providers", "collect", "-p", ".", "--json")]
    [InlineData("-v")]
    [InlineData("--version")]
    public void ShouldWriteStartupHeader_MachineReadableOutputOrVersion_IsFalse(
        params string[] args)
    {
        // Act
        var result = Program.ShouldWriteStartupHeader(args, isOutputRedirected: false);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void CreateUpdateCheckOptions_UsesThePackageAndItsOptOutVariable()
    {
        // Act
        var options = Program.CreateUpdateCheckOptions();

        // Assert
        options.PackageId.Should().Be("atc-coding-rules-updater");
        options.OptOutEnvironmentVariable.Should().Be("ATC_CODING_RULES_UPDATER_NO_UPDATE_CHECK");
        options.CurrentVersion.Should().NotBeNull();
    }
}