namespace Atc.CodingRules.Updater.Tests;

/// <summary>
/// Every command line shown in the README parses, and an option the command does not have is refused
/// instead of ignored. The commands do not run: an interceptor stops each one once its arguments are
/// parsed and bound.
/// </summary>
public sealed class CommandLineParsingTests
{
    [Theory]
    [InlineData(".")]
    [InlineData("run .")]
    [InlineData("run -p .")]
    [InlineData(@"run -p c:\temp\MyProject")]
    [InlineData(@"run -p c:\temp\MyProject -t DotNetCore --use-temporary-suppressions --organization-name MyCompany --repository-name MyRepo --verbose")]
    [InlineData(@"run -p c:\code\MyProject --verbose")]
    [InlineData("run -p . --dry-run --fail-on-changes")]
    [InlineData("run -p . --json")]
    [InlineData("run -s . --build-configuration Debug")]
    [InlineData("run -s . --build-property SkipObfuscation=true")]
    [InlineData("sanity-check .")]
    [InlineData(@"sanity-check -p c:\temp\MyProject")]
    [InlineData(@"sanity-check -p c:\temp\MyProject -t DotNetCore --verbose")]
    [InlineData("cpm validate -p .")]
    [InlineData("cpm validate -p . --json")]
    [InlineData("cpm migrate -p . --dry-run")]
    [InlineData("cpm migrate -p . --build-file MySolution.slnx")]
    [InlineData("analyzer-providers collect .")]
    [InlineData(@"analyzer-providers collect -p c:\temp\MyProject")]
    [InlineData(@"analyzer-providers collect -p c:\temp\MyProject --fetch-mode ReCollect --verbose")]
    [InlineData("analyzer-providers cleanup-cache")]
    [InlineData("analyzer-providers cleanup-cache --verbose")]
    [InlineData("options-file create .")]
    [InlineData("options-file create -p .")]
    [InlineData(@"options-file create -p c:\temp\MyProject")]
    [InlineData(@"options-file create -p c:\temp\MyProject -t DotNet5")]
    [InlineData("options-file validate .")]
    [InlineData(@"options-file validate -p c:\temp\MyProject")]
    [InlineData("sanity-check --projectPath . --projectTarget DotNet10")]
    [InlineData("run -p . --options-path atc-coding-rules-updater.json --verbose")]
    public async Task ReadmeCommandLine_Parses(string commandLine)
    {
        // Act
        var result = await ParseAsync(commandLine);

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("run -p . --bogus")]
    [InlineData("sanity-check -p . --bogus")]
    [InlineData("cpm validate -p . --bogus")]
    [InlineData("sanity-check -p . --dry-run")]
    [InlineData("run -p . --options-path atc-coding-rules-updater.json -v true")]
    public Task UnknownOption_IsRefused(string commandLine)
    {
        // Act
        var act = () => ParseAsync(commandLine);

        // Assert
        return act.Should().ThrowAsync<CommandParseException>();
    }

    private static async Task<bool> ParseAsync(string commandLine)
    {
        ArgumentNullException.ThrowIfNull(commandLine);

        var args = commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        args = Program.NormalizeLegacyOptionNames(args);
        args = Program.SetProjectPathFromDotArgumentIfNeeded(args);
        args = Program.SetHelpArgumentIfNeeded(args);

        var interceptor = new StopAfterParsingInterceptor();
        var app = CommandAppFactory.CreateWithRootCommand<RootCommand>(ServiceCollectionFactory.Create());
        app.ConfigureCommands();
        app.Configure(config =>
        {
            config.SetInterceptor(interceptor);
            config.PropagateExceptions();
        });

        try
        {
            await app.RunAsync(args);
        }
        catch (OperationCanceledException) when (interceptor.Parsed)
        {
            // Thrown by the interceptor, so the command does not run.
        }

        return interceptor.Parsed;
    }

    private sealed class StopAfterParsingInterceptor : ICommandInterceptor
    {
        public bool Parsed { get; private set; }

        public void Intercept(
            CommandContext context,
            CommandSettings settings)
        {
            Parsed = true;
            throw new OperationCanceledException("Parsed; the command is not run.");
        }
    }
}