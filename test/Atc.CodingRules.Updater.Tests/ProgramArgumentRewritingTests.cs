namespace Atc.CodingRules.Updater.Tests;

/// <summary>
/// Characterization tests for the argument pre-processing in <see cref="Program"/>. This logic
/// rewrites shorthand invocations (<c>atc-coding-rules-updater .</c>) into the full command form
/// before Spectre parses them, and had no test coverage.
/// </summary>
public sealed class ProgramArgumentRewritingTests
{
    [Fact]
    public void SetProjectPathFromDotArgumentIfNeeded_LeavesArgumentsUntouched_WhenNoDotPresent()
    {
        // Arrange
        string[] args = ["run", "-p", @"c:\temp\MyProject"];

        // Act
        var actual = Program.SetProjectPathFromDotArgumentIfNeeded(args);

        // Assert
        actual.Should().Equal(args);
    }

    [Fact]
    public void SetProjectPathFromDotArgumentIfNeeded_ExpandsBareDot_ToRunWithProjectPathAndVerbose()
    {
        // Arrange
        string[] args = ["."];

        // Act
        var actual = Program.SetProjectPathFromDotArgumentIfNeeded(args);

        // Assert
        actual.Should().Equal("run", "-p", Environment.CurrentDirectory, "--verbose");
    }

    [Fact]
    public void SetProjectPathFromDotArgumentIfNeeded_DoesNotInsertRun_WhenCommandAlreadyGiven()
    {
        // Arrange
        string[] args = ["sanity-check", "."];

        // Act
        var actual = Program.SetProjectPathFromDotArgumentIfNeeded(args);

        // Assert
        actual.Should().Equal("sanity-check", "-p", Environment.CurrentDirectory, "--verbose");
    }

    [Fact]
    public void SetProjectPathFromDotArgumentIfNeeded_DoesNotDuplicateProjectPathFlag_WhenAlreadyPresent()
    {
        // Arrange
        string[] args = ["run", "-p", "."];

        // Act
        var actual = Program.SetProjectPathFromDotArgumentIfNeeded(args);

        // Assert
        actual.Should().Equal("run", "-p", Environment.CurrentDirectory, "--verbose");
    }

    [Theory]
    [InlineData("run")]
    [InlineData("sanity-check")]
    public void SetProjectPathFromDotArgumentIfNeeded_KeepsTheGivenCommand_ForBareDot(
        string command)
    {
        // Act
        var actual = Program.SetProjectPathFromDotArgumentIfNeeded([command, "."]);

        // Assert
        actual.Should().Equal(command, "-p", Environment.CurrentDirectory, "--verbose");
    }

    [Theory]
    [InlineData("run")]
    [InlineData("sanity-check")]
    public void SetProjectPathFromDotArgumentIfNeeded_KeepsTheGivenCommand_ForProjectPathDot(
        string command)
    {
        // Act
        var actual = Program.SetProjectPathFromDotArgumentIfNeeded([command, "-p", ".", "--dry-run"]);

        // Assert
        actual.Should().Equal(command, "-p", Environment.CurrentDirectory, "--dry-run", "--verbose");
    }

    [Theory]
    [InlineData("validate")]
    [InlineData("migrate")]
    public void SetProjectPathFromDotArgumentIfNeeded_KeepsTheCpmBranchCommand_ForBareDot(
        string verb)
    {
        // Act
        var actual = Program.SetProjectPathFromDotArgumentIfNeeded(["cpm", verb, "."]);

        // Assert
        actual.Should().Equal("cpm", verb, "-p", Environment.CurrentDirectory, "--verbose");
    }

    [Theory]
    [InlineData("validate")]
    [InlineData("migrate")]
    public void SetProjectPathFromDotArgumentIfNeeded_KeepsTheCpmBranchCommand_ForProjectPathDot(
        string verb)
    {
        // Act
        var actual = Program.SetProjectPathFromDotArgumentIfNeeded(["cpm", verb, "-p", ".", "--dry-run"]);

        // Assert
        actual.Should().Equal("cpm", verb, "-p", Environment.CurrentDirectory, "--dry-run", "--verbose");
    }

    /// <summary>
    /// Every camelCase long option name that has been released, and the kebab-case name it now
    /// maps to. Existing scripts use these spellings, so each one must keep working; removing an
    /// entry from <see cref="Program.LegacyOptionNames"/> fails this list.
    /// </summary>
    public static TheoryData<string, string> ReleasedOptionNames => new()
    {
        { "--projectPath", "--project-path" },
        { "--optionsPath", "--options-path" },
        { "--projectTarget", "--project-target" },
        { "--useLatestMinorNugetVersion", "--use-latest-minor-nuget-version" },
        { "--useTemporarySuppressions", "--use-temporary-suppressions" },
        { "--temporarySuppressionPath", "--temporary-suppression-path" },
        { "--temporarySuppressionAsExcel", "--temporary-suppression-as-excel" },
        { "--buildFile", "--build-file" },
        { "--buildConfiguration", "--build-configuration" },
        { "--buildProperty", "--build-property" },
        { "--fetchMode", "--fetch-mode" },
        { "--organizationName", "--organization-name" },
        { "--repositoryName", "--repository-name" },
        { "--forceNugetRefresh", "--force-nuget-refresh" },
        { "--failOnChanges", "--fail-on-changes" },
        { "--includeProviders", "--include-providers" },
        { "--excludeProviders", "--exclude-providers" },
    };

    [Theory]
    [MemberData(nameof(ReleasedOptionNames))]
    public void NormalizeLegacyOptionNames_MapsReleasedCamelCaseName_ToKebabCase(
        string legacyName,
        string kebabName)
    {
        // Act
        var actual = Program.NormalizeLegacyOptionNames(["run", legacyName, "value"]);

        // Assert
        actual.Should().Equal("run", kebabName, "value");
    }

    [Theory]
    [MemberData(nameof(ReleasedOptionNames))]
    public void NormalizeLegacyOptionNames_MapsInlineValueForms(
        string legacyName,
        string kebabName)
    {
        // Act
        var actual = Program.NormalizeLegacyOptionNames([$"{legacyName}=a", $"{legacyName}:b"]);

        // Assert
        actual.Should().Equal($"{kebabName}=a", $"{kebabName}:b");
    }

    [Fact]
    public void NormalizeLegacyOptionNames_IgnoresLetterCase()
    {
        // Act
        var actual = Program.NormalizeLegacyOptionNames(["--PROJECTPATH", "."]);

        // Assert
        actual.Should().Equal("--project-path", ".");
    }

    [Fact]
    public void NormalizeLegacyOptionNames_LeavesKebabNamesValuesAndCommandsAlone()
    {
        // Arrange
        string[] args = ["cpm", "migrate", "--project-path", @"c:\repo", "--dry-run", "-p", "projectPath"];

        // Act
        var actual = Program.NormalizeLegacyOptionNames(args);

        // Assert
        actual.Should().Equal(args);
    }

    [Fact]
    public void LegacyOptionNames_MapOnlyToOptionNamesTheCliDefines()
    {
        // Arrange
        var definedLongNames = typeof(ArgumentCommandConstants)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(x => x.IsLiteral)
            .Select(x => (string)x.GetRawConstantValue()!)
            .Where(x => x.StartsWith("--", StringComparison.Ordinal))
            .ToList();

        // Act + Assert
        Program.LegacyOptionNames.Values.Should().OnlyContain(x => definedLongNames.Contains(x));
    }

    /// <summary>
    /// The shorthand rewrite inserts <c>run</c> unless a known command is present. A command
    /// missing from that list is silently turned into <c>run &lt;command&gt;</c>, which is how the
    /// former <c>migrate-to-cpm -p .</c> broke. This guard fails as soon as a new top-level
    /// command constant is added without being recognised.
    /// </summary>
    [Fact]
    public void CommandNames_ContainsEveryTopLevelCommand()
    {
        // Arrange
        // Sub-commands only ever appear after their branch name, which is itself recognised.
        string[] subCommands = ["collect", "cleanup-cache", "validate", "migrate"];

        var topLevelCommands = typeof(NameCommandConstants)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(x => x.IsLiteral)
            .Select(x => (string)x.GetRawConstantValue()!)
            .Except(subCommands, StringComparer.Ordinal)
            .Append(Atc.Console.Spectre.CommandConstants.NameOptionsFile);

        // Act + Assert
        Program.CommandNames.Should().Contain(topLevelCommands);
    }

    [Fact]
    public void SetHelpArgumentIfNeeded_ReturnsHelp_WhenNoArgumentsGiven()
    {
        // Act
        var actual = Program.SetHelpArgumentIfNeeded([]);

        // Assert
        actual.Should().Equal("-h");
    }

    [Fact]
    public void SetHelpArgumentIfNeeded_ReturnsCommandScopedHelp_WhenProjectPathMissing()
    {
        // Act
        var actual = Program.SetHelpArgumentIfNeeded(["sanity-check"]);

        // Assert
        actual.Should().Equal("sanity-check", "-h");
    }

    [Fact]
    public void SetHelpArgumentIfNeeded_ReturnsBranchHelp_ForCpmCommandWithoutProjectPath()
    {
        // Act
        var actual = Program.SetHelpArgumentIfNeeded(["cpm", "migrate"]);

        // Assert
        actual.Should().Equal("cpm", "migrate", "-h");
    }

    [Fact]
    public void SetHelpArgumentIfNeeded_ReturnsBranchHelp_ForCpmWithoutCommand()
    {
        // Act
        var actual = Program.SetHelpArgumentIfNeeded(["cpm"]);

        // Assert
        actual.Should().Equal("cpm", "-h");
    }

    [Theory]
    [InlineData("cpm", "validate", "--help")]
    [InlineData("cpm", "migrate", "-h")]
    [InlineData("run", "--help", null)]
    public void SetHelpArgumentIfNeeded_LeavesExplicitHelpRequestsAlone(
        string first,
        string second,
        string? third)
    {
        // Arrange
        string[] args = third is null ? [first, second] : [first, second, third];

        // Act
        var actual = Program.SetHelpArgumentIfNeeded(args);

        // Assert
        actual.Should().Equal(args);
    }

    [Fact]
    public void SetHelpArgumentIfNeeded_LeavesCleanupCacheAlone_BecauseItNeedsNoProjectPath()
    {
        // Arrange
        string[] args = ["analyzer-providers", "cleanup-cache"];

        // Act
        var actual = Program.SetHelpArgumentIfNeeded(args);

        // Assert
        actual.Should().Equal(args);
    }

    [Fact]
    public void SetHelpArgumentIfNeeded_LeavesArgumentsUntouched_WhenProjectPathGiven()
    {
        // Arrange
        string[] args = ["run", "-p", @"c:\temp\MyProject"];

        // Act
        var actual = Program.SetHelpArgumentIfNeeded(args);

        // Assert
        actual.Should().Equal(args);
    }
}