namespace Atc.CodingRules.Updater.CLI.Commands;

public class RootCommand : AsyncCommand<BaseCommandSettings>
{
    public override Task<int> ExecuteAsync(
        CommandContext context,
        BaseCommandSettings settings,
        CancellationToken cancellationToken)
        => Task.FromResult(ConsoleExitStatusCodes.Success);
}