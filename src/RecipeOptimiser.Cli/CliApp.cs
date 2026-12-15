using System.Globalization;
using RecipeOptimiser.Domain.Seeding;
using RecipeOptimiser.Domain.Validation;
using RecipeOptimiser.Solvers;

namespace RecipeOptimiser.Cli;

/// <summary>The command-line tool. It only reads arguments and prints; the work is done by the solvers.</summary>
public static class CliApp
{
    /// <summary>The command finished.</summary>
    public const int Success = 0;

    /// <summary>The input could not be used, or the problem could not be solved.</summary>
    public const int Failure = 1;

    /// <summary>The command line was wrong.</summary>
    public const int UsageError = 2;

    /// <summary>The user stopped the command, as with Ctrl+C.</summary>
    public const int Cancelled = 130;

    private const string Usage = """
        Finds the meal plan that feeds the most people.

        Usage: optimise [options]

        Options:
          --pantry <file>       Pantry JSON file. Default: the seeded pantry.
          --recipes <file>      Recipe JSON file. Default: the seeded recipes.
          --solver <name>       {0}
                                Default: {1}.
          --tie-break <name>    {2}
                                Default: {3}.
          --all                 List every optimal plan, not only the recommended one.
          --time-limit <secs>   Stop if solving takes longer. Default: no limit.
          -h, --help            Show this help.

        Exit codes: 0 done, 1 could not solve, 2 wrong usage, 130 cancelled.
        """;

    /// <summary>Runs the command.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="output">Where results go.</param>
    /// <param name="error">Where problems go.</param>
    /// <param name="cancellationToken">Stops the command.</param>
    /// <returns>The exit code.</returns>
    public static int Run(
        IReadOnlyList<string> args, TextWriter output, TextWriter error, CancellationToken cancellationToken = default)
    {
        var (options, mistakes) = CliOptions.Parse(args);

        if (options is null)
        {
            foreach (var mistake in mistakes)
            {
                error.WriteLine(mistake);
            }

            error.WriteLine("Run 'optimise --help' for usage.");
            return UsageError;
        }

        if (options.ShowHelp)
        {
            output.WriteLine(string.Format(
                CultureInfo.InvariantCulture,
                Usage,
                string.Join(", ", SolverCatalog.All.Select(s => s.Name)),
                SolverCatalog.DefaultName,
                string.Join(", ", Solvers.TieBreaks.TieBreakRules.All.Select(r => r.Name)),
                Solvers.TieBreaks.TieBreakRules.DefaultName));
            return Success;
        }

        Domain.MealProblem problem;

        try
        {
            var seeds = Path.Combine(AppContext.BaseDirectory, "data");
            problem = SeedDataLoader.Load(
                options.RecipesPath ?? Path.Combine(seeds, "recipes.json"),
                options.PantryPath ?? Path.Combine(seeds, "pantry.json"));
        }
        catch (DomainValidationException invalid)
        {
            error.WriteLine("The input is not valid:");
            foreach (var problemFound in invalid.Errors)
            {
                error.WriteLine($"  {problemFound.Field}: {problemFound.Message}");
            }

            return Failure;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            error.WriteLine($"Cannot read the input: {exception.Message}");
            return Failure;
        }

        using var timeout = options.TimeLimit is { } limit ? new CancellationTokenSource(limit) : new CancellationTokenSource();
        using var either = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);

        try
        {
            var outcome = MealPlanOptimiser.Optimise(problem, options.Solver, options.TieBreak, either.Token);
            Report.Write(output, problem, outcome, options.Solver, options.TieBreak, options.ListAll);
            return Success;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            error.WriteLine("Cancelled.");
            return Cancelled;
        }
        catch (OperationCanceledException)
        {
            error.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"Stopped: solving took longer than {options.TimeLimit!.Value.TotalSeconds:0.###} seconds."));
            return Failure;
        }
        catch (SolverLimitExceededException tooLarge)
        {
            error.WriteLine($"The problem is too large for {options.Solver.Name}: {tooLarge.Message}");
            return Failure;
        }
    }
}
