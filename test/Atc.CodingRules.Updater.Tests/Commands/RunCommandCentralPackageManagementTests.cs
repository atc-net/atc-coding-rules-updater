namespace Atc.CodingRules.Updater.Tests.Commands;

public sealed class RunCommandCentralPackageManagementTests
{
    [Fact]
    public void OptionsFile_DefaultsToAutoDetection()
    {
        // Act
        var actual = new OptionsFile();

        // Assert
        actual.CentralPackageManagement.Should().Be(CentralPackageManagementMode.Auto);
    }

    [Fact]
    public async Task CreateDefault_ReadsCentralPackageManagementFromOptionsFile()
    {
        // Arrange
        using var workspace = new TestWorkspace();
        workspace.WriteFile(
            "atc-coding-rules-updater.json",
            """{ "projectTarget": "DotNet10", "centralPackageManagement": "Disabled" }""");

        // Act
        var actual = await OptionsHelper.CreateDefault(workspace.Root, settingsOptionsPath: null, CancellationToken.None);

        // Assert
        actual.CentralPackageManagement.Should().Be(CentralPackageManagementMode.Disabled);
    }

    [Fact]
    public async Task GetOptionsFromFileAndUserArguments_AppliesCentralPackageManagementFlag()
    {
        // Arrange
        using var workspace = new TestWorkspace();
        var settings = new RunCommandSettings
        {
            ProjectPath = workspace.Root.FullName,
            CentralPackageManagement = new FlagValue<CentralPackageManagementMode>
            {
                IsSet = true,
                Value = CentralPackageManagementMode.Disabled,
            },
        };

        // Act
        var actual = await RunCommand.GetOptionsFromFileAndUserArguments(settings, workspace.Root, CancellationToken.None);

        // Assert
        actual.CentralPackageManagement.Should().Be(CentralPackageManagementMode.Disabled);
    }

    [Fact]
    public void RunSummary_OmitsCentralPackageManagementFromJson_WhenNotSet()
    {
        // Act
        // Repositories that do not use CPM must get exactly the JSON they got before.
        var actual = RunCommand.SerializeJson(new RunSummary());

        // Assert
        actual.Should().NotContain("CentralPackageManagement");
    }

    [Fact]
    public void RunSummary_IncludesCentralPackageManagementInJson_WhenEnabled()
    {
        // Act
        var actual = RunCommand.SerializeJson(new RunSummary { CentralPackageManagement = true });

        // Assert
        actual.Should().Contain("\"CentralPackageManagement\": true");
    }
}