namespace Atc.CodingRules.Updater.Tests.Commands;

/// <summary>
/// Characterization tests for <see cref="RunCommand.GetBuildFile"/>. These pin the existing
/// behaviour so the colon-based "is this absolute?" heuristic can be replaced by a plain
/// <see cref="Path.Combine(string, string)"/> without changing what callers observe.
/// </summary>
public sealed class RunCommandTests
{
    private static readonly DirectoryInfo ProjectPath = new(
        Path.Combine(Path.GetTempPath(), "atc-coding-rules-updater-run-command-test"));

    [Fact]
    public void GetBuildFile_ReturnsNull_WhenBuildFileNotSet()
    {
        // Act
        var actual = RunCommand.GetBuildFile(CreateSettings(buildFile: null), ProjectPath);

        // Assert
        actual.Should().BeNull();
    }

    [Fact]
    public void GetBuildFile_ReturnsNull_WhenBuildFileIsEmpty()
    {
        // Act
        var actual = RunCommand.GetBuildFile(CreateSettings(string.Empty), ProjectPath);

        // Assert
        actual.Should().BeNull();
    }

    [Fact]
    public void GetBuildFile_ResolvesRelativeFileNameAgainstProjectPath()
    {
        // Act
        var actual = RunCommand.GetBuildFile(CreateSettings("My.sln"), ProjectPath);

        // Assert
        actual.Should().NotBeNull();
        actual.FullName.Should().Be(Path.Combine(ProjectPath.FullName, "My.sln"));
    }

    [Fact]
    public void GetBuildFile_ResolvesRelativeSubPathAgainstProjectPath()
    {
        // Act
        var actual = RunCommand.GetBuildFile(CreateSettings(Path.Combine("src", "My.csproj")), ProjectPath);

        // Assert
        actual.Should().NotBeNull();
        actual.FullName.Should().Be(Path.Combine(ProjectPath.FullName, "src", "My.csproj"));
    }

    [Fact]
    public void GetBuildFile_KeepsAbsolutePathUnchanged()
    {
        // Arrange
        var absolute = Path.Combine(Path.GetTempPath(), "elsewhere", "Other.sln");

        // Act
        var actual = RunCommand.GetBuildFile(CreateSettings(absolute), ProjectPath);

        // Assert
        actual.Should().NotBeNull();
        actual.FullName.Should().Be(absolute);
    }

    [Fact]
    public async Task ExecuteInternalAsync_ReturnsFailure_WhenProjectPathDoesNotExist()
    {
        // Arrange
        var command = new RunCommand(NullLogger<RunCommand>.Instance);
        var settings = new RunCommandSettings
        {
            ProjectPath = Path.Combine(Path.GetTempPath(), "atc-coding-rules-updater-does-not-exist"),
        };

        // Act
        var actual = await command.ExecuteInternalAsync(settings, CancellationToken.None);

        // Assert
        actual.Should().Be(ConsoleExitStatusCodes.Failure);
    }

    private static RunCommandSettings CreateSettings(string? buildFile)
        => new()
        {
            ProjectPath = ProjectPath.FullName,
            BuildFile = buildFile is null
                ? new FlagValue<string>()
                : new FlagValue<string> { IsSet = true, Value = buildFile },
        };
}