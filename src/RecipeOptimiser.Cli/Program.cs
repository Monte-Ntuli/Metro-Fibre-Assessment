using RecipeOptimiser.Cli;

using var cancellation = new CancellationTokenSource();

// Ctrl+C stops the search cleanly instead of killing the process.
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

return CliApp.Run(args, Console.Out, Console.Error, cancellation.Token);
