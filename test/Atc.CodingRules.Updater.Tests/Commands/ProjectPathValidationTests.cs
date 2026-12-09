namespace Atc.CodingRules.Updater.Tests.Commands;

/// <summary>
/// A missing or wrong <c>--project-path</c> is reported with the option as the user types it,
/// not with the name of the settings property.
/// </summary>
public sealed class ProjectPathValidationTests
{
    private readonly ITestOutputHelper testOutput;

    public ProjectPathValidationTests(ITestOutputHelper testOutput)
        => this.testOutput = testOutput;

    [Fact]
    public void Validate_ProjectPathNotSet_NamesTheOption()
    {
        // Act
        var actual = new ProjectBaseCommandSettings().Validate();

        // Assert
        actual.Successful.Should().BeFalse();
        actual.Message.Should().Be("--project-path is not set.");
    }

    [Fact]
    public void Validate_ProjectPathSet_IsSuccessful()
    {
        // Act
        var actual = new ProjectBaseCommandSettings { ProjectPath = "." }.Validate();

        // Assert
        actual.Successful.Should().BeTrue();
    }

    [Fact]
    public void GetExistingProjectPath_NotSet_NamesTheOption()
    {
        // Arrange
        using var logger = testOutput.BuildLogger(LogLevel.Trace);

        // Act
        var actual = ProjectHelper.GetExistingProjectPath(logger, string.Empty);

        // Assert
        actual.Should().BeNull();
        logger.Last!.Message.Should().EndWith("--project-path is not set.");
    }

    [Fact]
    public void GetExistingProjectPath_DoesNotExist_NamesTheOptionAndThePath()
    {
        // Arrange
        using var logger = testOutput.BuildLogger(LogLevel.Trace);
        var missing = Path.Combine(Path.GetTempPath(), "atc-coding-rules-updater-tests", Guid.NewGuid().ToString("N"));

        // Act
        var actual = ProjectHelper.GetExistingProjectPath(logger, missing);

        // Assert
        actual.Should().BeNull();
        logger.Last!.Message.Should().Contain($"--project-path does not exist: {missing}");
    }
}