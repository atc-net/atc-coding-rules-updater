[assembly: CLSCompliant(false)]

// ReSharper disable InvertIf
namespace Atc.CodingRules.Updater.CLI;

[ExcludeFromCodeCoverage]
public static class Program
{
    /// <summary>
    /// The NuGet package id of the tool, which the update check looks up.
    /// </summary>
    internal const string PackageId = "atc-coding-rules-updater";

    /// <summary>
    /// The environment variable that turns the start-up update check off (<c>1</c> or <c>true</c>).
    /// </summary>
    internal const string NoUpdateCheckVariable = "ATC_CODING_RULES_UPDATER_NO_UPDATE_CHECK";

    public static async Task<int> Main(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        // Must happen before ServiceCollectionFactory.Create, which snapshots the console for the
        // logger. CommandAppFactory sets UTF-8 too, but it runs after that snapshot is taken, so on
        // a console using an OEM code page every emoji written by the logger degrades to '?'.
        System.Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        // Legacy names first: the steps below look for the current --project-path spelling.
        args = NormalizeLegacyOptionNames(args);
        var startupArgs = args;
        args = SetProjectPathFromDotArgumentIfNeeded(args);
        args = SetHelpArgumentIfNeeded(args);

        var configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .Build();

        var consoleLoggerConfiguration = new ConsoleLoggerConfiguration();
        configuration
            .GetRequiredSection("ConsoleLogger")
            .Bind(consoleLoggerConfiguration);

        ProgramCsHelper.SetMinimumLogLevelIfNeeded(args, consoleLoggerConfiguration);

        if (ShouldWriteStartupHeader(startupArgs, System.Console.IsOutputRedirected))
        {
            await WriteStartupHeaderAsync(startupArgs);
        }

        var serviceCollection = ServiceCollectionFactory.Create(consoleLoggerConfiguration);

        var app = CommandAppFactory.CreateWithRootCommand<RootCommand>(serviceCollection);
        app.ConfigureCommands();

        var exitCode = await app.RunAsync(args);

        // Spectre returns a negative code for invalid arguments, such as an unknown option or a validation
        // error, and the tool exits with 0 or 1 only
        return exitCode < 0
            ? ConsoleExitStatusCodes.Failure
            : exitCode;
    }

    /// <summary>
    /// Every top-level command. The shorthand rewrite inserts <c>run</c> only when none of these is
    /// present, so a command missing here is silently turned into <c>run &lt;command&gt;</c>.
    /// </summary>
    internal static readonly string[] CommandNames =
    [
        NameCommandConstants.Run,
        NameCommandConstants.SanityCheck,
        NameCommandConstants.Cpm,
        CommandConstants.NameOptionsFile,
        NameCommandConstants.AnalyzerProviders,
    ];

    /// <summary>
    /// The camelCase long option names released before options moved to kebab-case, mapped to
    /// their current name. Existing scripts use them, so they keep working, but only the
    /// kebab-case names are shown in <c>--help</c> and the docs.
    /// </summary>
    internal static readonly IReadOnlyDictionary<string, string> LegacyOptionNames =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["--projectPath"] = ArgumentCommandConstants.LongProjectPath,
            ["--optionsPath"] = ArgumentCommandConstants.LongOptionsTarget,
            ["--projectTarget"] = ArgumentCommandConstants.LongProjectTarget,
            ["--useLatestMinorNugetVersion"] = ArgumentCommandConstants.LongUseLatestMinorNugetVersion,
            ["--useTemporarySuppressions"] = ArgumentCommandConstants.LongUseTemporarySuppressions,
            ["--temporarySuppressionPath"] = ArgumentCommandConstants.LongTemporarySuppressionPath,
            ["--temporarySuppressionAsExcel"] = ArgumentCommandConstants.LongTemporarySuppressionAsExcel,
            ["--buildFile"] = ArgumentCommandConstants.LongBuildFile,
            ["--buildConfiguration"] = ArgumentCommandConstants.LongBuildConfiguration,
            ["--buildProperty"] = ArgumentCommandConstants.LongBuildProperty,
            ["--fetchMode"] = ArgumentCommandConstants.LongFetchMode,
            ["--organizationName"] = ArgumentCommandConstants.LongOrganizationName,
            ["--repositoryName"] = ArgumentCommandConstants.LongRepositoryName,
            ["--forceNugetRefresh"] = ArgumentCommandConstants.LongForceNugetRefresh,
            ["--failOnChanges"] = ArgumentCommandConstants.LongFailOnChanges,
            ["--includeProviders"] = ArgumentCommandConstants.LongIncludeProviders,
            ["--excludeProviders"] = ArgumentCommandConstants.LongExcludeProviders,
        };

    /// <summary>
    /// Rewrites released camelCase option names to their kebab-case name, including the
    /// <c>--name=value</c> and <c>--name:value</c> forms. Anything else is left untouched.
    /// </summary>
    internal static string[] NormalizeLegacyOptionNames(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        return args
            .Select(NormalizeLegacyOptionName)
            .ToArray();
    }

    private static string NormalizeLegacyOptionName(string argument)
    {
        if (!argument.StartsWith("--", StringComparison.Ordinal))
        {
            return argument;
        }

        var separatorIndex = argument.IndexOfAny(['=', ':']);
        var name = separatorIndex < 0 ? argument : argument[..separatorIndex];

        return LegacyOptionNames.TryGetValue(name, out var currentName)
            ? currentName + (separatorIndex < 0 ? string.Empty : argument[separatorIndex..])
            : argument;
    }

    internal static string[] SetProjectPathFromDotArgumentIfNeeded(
        string[] args)
    {
        if (!args.Contains(".", StringComparer.Ordinal))
        {
            return args;
        }

        var newArgs = new List<string>();

        foreach (var s in args)
        {
            if (".".Equals(s, StringComparison.Ordinal))
            {
                if (!(args.Contains(ArgumentCommandConstants.ShortProjectPath, StringComparer.OrdinalIgnoreCase) ||
                      args.Contains(ArgumentCommandConstants.LongProjectPath, StringComparer.OrdinalIgnoreCase)))
                {
                    newArgs.Add(ArgumentCommandConstants.ShortProjectPath);
                }

                newArgs.Add(Environment.CurrentDirectory);
            }
            else
            {
                newArgs.Add(s);
            }
        }

        if (!newArgs.Exists(x => CommandNames.Contains(x, StringComparer.OrdinalIgnoreCase)) &&
            (newArgs.Contains(ArgumentCommandConstants.ShortProjectPath, StringComparer.OrdinalIgnoreCase) ||
             newArgs.Contains(ArgumentCommandConstants.LongProjectPath, StringComparer.OrdinalIgnoreCase)))
        {
            newArgs.Insert(0, NameCommandConstants.Run);
        }

        if (!newArgs.Contains(CommandConstants.ArgumentLongVerbose, StringComparer.OrdinalIgnoreCase))
        {
            newArgs.Add(CommandConstants.ArgumentLongVerbose);
        }

        return [.. newArgs];
    }

    internal static string[] SetHelpArgumentIfNeeded(string[] args)
    {
        if (args.Length == 0)
        {
            return [CommandConstants.ArgumentShortHelp];
        }

        // An explicit help request already says which help to show.
        if (args.Contains(CommandConstants.ArgumentShortHelp, StringComparer.Ordinal) ||
            args.Contains(CommandConstants.ArgumentLongHelp, StringComparer.OrdinalIgnoreCase))
        {
            return args;
        }

        if (args.Contains(NameCommandConstants.AnalyzerProviders, StringComparer.OrdinalIgnoreCase) &&
            args.Contains(NameCommandConstants.AnalyzerProvidersCleanupCache, StringComparer.OrdinalIgnoreCase))
        {
            return args;
        }

        if (!(args.Contains(ArgumentCommandConstants.ShortProjectPath, StringComparer.OrdinalIgnoreCase) ||
              args.Contains(ArgumentCommandConstants.LongProjectPath, StringComparer.OrdinalIgnoreCase)))
        {
            if (args.Contains(NameCommandConstants.SanityCheck, StringComparer.OrdinalIgnoreCase))
            {
                return [NameCommandConstants.SanityCheck, CommandConstants.ArgumentShortHelp];
            }

            if (args.Contains(NameCommandConstants.Cpm, StringComparer.OrdinalIgnoreCase))
            {
                var verb = args.FirstOrDefault(x =>
                    x.Equals(NameCommandConstants.CpmValidate, StringComparison.OrdinalIgnoreCase) ||
                    x.Equals(NameCommandConstants.CpmMigrate, StringComparison.OrdinalIgnoreCase));

                return verb is null
                    ? [NameCommandConstants.Cpm, CommandConstants.ArgumentShortHelp]
                    : [NameCommandConstants.Cpm, verb, CommandConstants.ArgumentShortHelp];
            }

            if (args.Contains(CommandConstants.NameOptionsFile, StringComparer.OrdinalIgnoreCase) &&
                (args.Contains(CommandConstants.NameOptionsFileCreate, StringComparer.OrdinalIgnoreCase) ||
                 args.Contains(CommandConstants.NameOptionsFileValidate, StringComparer.OrdinalIgnoreCase)))
            {
                return [CommandConstants.NameOptionsFile, CommandConstants.ArgumentShortHelp];
            }

            if (args.Contains(NameCommandConstants.AnalyzerProviders, StringComparer.OrdinalIgnoreCase) &&
                args.Contains(NameCommandConstants.AnalyzerProvidersCollect, StringComparer.OrdinalIgnoreCase))
            {
                return [NameCommandConstants.AnalyzerProviders, CommandConstants.ArgumentShortHelp];
            }

            if (args.Contains(NameCommandConstants.Run, StringComparer.OrdinalIgnoreCase))
            {
                return [NameCommandConstants.Run, CommandConstants.ArgumentShortHelp];
            }
        }

        return args;
    }

    /// <summary>
    /// Tells whether the banner and the update check are written before the command runs. They are written
    /// only to a terminal: not when the output is redirected (a pipe, a CI log, a coding agent), not for
    /// <c>--json</c>, whose output is read by a program, and not for <c>-v</c> or <c>--version</c>.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="isOutputRedirected">Whether the standard output is redirected.</param>
    /// <returns><see langword="true"/> when the banner and the update check are written; otherwise <see langword="false"/>.</returns>
    internal static bool ShouldWriteStartupHeader(
        string[] args,
        bool isOutputRedirected)
    {
        ArgumentNullException.ThrowIfNull(args);

        return !isOutputRedirected &&
               !args.Any(arg =>
                   IsOption(arg, ArgumentCommandConstants.LongOutputJson) ||
                   arg.Equals(CommandConstants.ArgumentShortVersion, StringComparison.Ordinal) ||
                   arg.Equals(CommandConstants.ArgumentLongVersion, StringComparison.Ordinal));
    }

    /// <summary>
    /// The options of the start-up update check: the tool's package, its own opt-out variable and the version
    /// of the running tool.
    /// </summary>
    /// <returns>The options.</returns>
    internal static CliUpdateCheckOptions CreateUpdateCheckOptions()
        => new(PackageId)
        {
            CurrentVersion = CliHelper.GetCurrentVersion(),
            OptOutEnvironmentVariable = NoUpdateCheckVariable,
        };

    private static Task WriteStartupHeaderAsync(string[] args)
    {
        StartupBanner.Print(GetDisplayVersion());

        // Best effort: nuget.org is asked within 2 seconds, and nothing is written when it does not answer,
        // for a development build, in CI (CI=true) or when ATC_CODING_RULES_UPDATER_NO_UPDATE_CHECK is set.
        return CliUpdateCheckHelper.CheckForUpdatesAsync(args, CreateUpdateCheckOptions());
    }

    /// <summary>
    /// The version of the running tool as the banner and <c>--version</c> show it: the informational version
    /// without the <c>+</c> build metadata.
    /// </summary>
    /// <returns>The version, or <c>dev</c> when the assembly has no informational version.</returns>
    internal static string GetDisplayVersion()
        => typeof(Program).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion.Split('+')[0] ?? "dev";

    private static bool IsOption(
        string arg,
        string optionName)
        => arg.Equals(optionName, StringComparison.Ordinal) ||
           arg.StartsWith(optionName + "=", StringComparison.Ordinal) ||
           arg.StartsWith(optionName + ":", StringComparison.Ordinal);
}