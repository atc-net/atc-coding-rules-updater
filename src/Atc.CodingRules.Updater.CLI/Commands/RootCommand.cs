namespace Atc.CodingRules.Updater.CLI.Commands;

public class RootCommand : AsyncCommand<RootCommandSettings>
{
    public override Task<int> ExecuteAsync(
        CommandContext context,
        RootCommandSettings settings,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(settings);

        if (settings.IsOptionValueTrue(settings.Version))
        {
            System.Console.WriteLine(CliHelper.GetCurrentVersion().ToString());
        }

        return Task.FromResult(ConsoleExitStatusCodes.Success);
    }
}