namespace Atc.CodingRules.Updater.Tests;

/// <summary>
/// Runs the real CLI as a process, as a user would. Unit tests of the argument rewriting and of
/// the commands cannot catch a command that Spectre never reaches (the former
/// <c>migrate-to-cpm -p .</c> was rewritten into <c>run migrate-to-cpm</c>); these can. None of
/// these commands needs the network.
/// </summary>
public sealed class ProgramProcessTests
{
    private const string MigratableProject = "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <ItemGroup>\n    <PackageReference Include=\"Atc\" Version=\"3.0.186\" />\n  </ItemGroup>\n</Project>";

    private static readonly string CliAssembly = Path.Combine(AppContext.BaseDirectory, "atc-coding-rules-updater.dll");

    [Fact]
    public async Task CpmHelp_ListsValidateAndMigrate()
    {
        // Arrange
        using var workspace = new TestWorkspace();

        // Act
        var (exitCode, output) = await RunCli(workspace, "cpm", "--help");

        // Assert
        exitCode.Should().Be(0);
        output.Should().Contain("validate").And.Contain("migrate");
    }

    [Fact]
    public async Task CpmValidate_WithDotProjectPath_RunsTheValidateCommand()
    {
        // Arrange
        using var workspace = new TestWorkspace();
        workspace.WriteFile("src/App/App.csproj", MigratableProject);

        // Act
        var (exitCode, output) = await RunCli(workspace, "cpm", "validate", "-p", ".", "--json");

        // Assert
        output.Should().NotContain("Unknown command");
        exitCode.Should().Be(0);
        output.Should().Contain("\"Outcome\": \"DryRun\"");
        workspace.FileExists("Directory.Packages.props").Should().BeFalse();
    }

    [Fact]
    public async Task RedirectedOutput_WritesNoBanner()
    {
        // Arrange
        using var workspace = new TestWorkspace();
        workspace.WriteFile("src/App/App.csproj", MigratableProject);

        // Act
        var (exitCode, output) = await RunCli(workspace, "cpm", "validate", "-p", ".");

        // Assert
        exitCode.Should().Be(0, output);
        output.Should().NotContain("█").And.NotContain("Docs");
        output.Should().NotMatchRegex("[⠀-⣿]");
    }

    [Fact]
    public async Task UnknownOption_ExitsWithOne()
    {
        // Arrange
        using var workspace = new TestWorkspace();
        workspace.WriteFile("src/App/App.csproj", MigratableProject);

        // Act
        var (exitCode, output) = await RunCli(workspace, "cpm", "validate", "-p", ".", "--bogus");

        // Assert
        exitCode.Should().Be(1, output);
        output.Should().Contain("Unknown option 'bogus'");
    }

    [Fact]
    public async Task ValidationError_ExitsWithOne()
    {
        // Arrange
        using var workspace = new TestWorkspace();

        // Act
        var (exitCode, output) = await RunCli(workspace, "cpm", "validate", "-p", string.Empty);

        // Assert
        exitCode.Should().Be(1, output);
        output.Should().Contain("--project-path is not set.");
    }

    [Theory]
    [InlineData("--version")]
    [InlineData("-v")]
    public async Task Version_PrintsOnlyTheVersion(string option)
    {
        // Arrange
        using var workspace = new TestWorkspace();

        // Act
        var (exitCode, output) = await RunCli(workspace, option);

        // Assert
        exitCode.Should().Be(0, output);
        output.Trim().Should().Be(Program.GetDisplayVersion()).And.MatchRegex(@"^\d+\.\d+\.\d+");
    }

    [Fact]
    public async Task SanityCheck_AcceptsTheReleasedCamelCaseOptionNames()
    {
        // Arrange
        using var workspace = new TestWorkspace();

        // Act
        var (exitCode, output) = await RunCli(workspace, "sanity-check", "--projectPath", workspace.Root.FullName, "--projectTarget", "DotNet10", "--json");

        // Assert
        exitCode.Should().Be(0, output);
        output.TrimStart().Should().StartWith("[");
    }

    [Fact]
    public async Task RunHelp_DocumentsOnlyKebabCaseOptionNames()
    {
        // Arrange
        using var workspace = new TestWorkspace();

        // Act
        var (exitCode, output) = await RunCli(workspace, "run", "--help");

        // Assert
        exitCode.Should().Be(0);
        output.Should().Contain("--project-path").And.Contain("--options-path");
        output.Should().NotContain("--projectPath").And.NotContain("--optionsPath");
    }

    private static Task<(int ExitCode, string Output)> RunCli(
        TestWorkspace workspace,
        params string[] arguments)
        => DotnetCli.Run(workspace.Root, [CliAssembly, .. arguments]);
}