using System.Globalization;
using RecipeOptimiser.Solvers;
using RecipeOptimiser.Solvers.TieBreaks;

namespace RecipeOptimiser.Cli;

/// <summary>What was asked for on the command line.</summary>
internal sealed class CliOptions
{
    private static readonly string[] ValueOptions = ["--pantry", "--recipes", "--solver", "--tie-break", "--time-limit"];

    public bool ShowHelp { get; private set; }

    public bool ListAll { get; private set; }

    public string? PantryPath { get; private set; }

    public string? RecipesPath { get; private set; }

    public IMealPlanSolver Solver { get; private set; } = SolverCatalog.Find(SolverCatalog.DefaultName)!;

    public ITieBreakRule TieBreak { get; private set; } = TieBreakRules.Find(TieBreakRules.DefaultName)!;

    public TimeSpan? TimeLimit { get; private set; }

    /// <summary>Reads the arguments, or returns every mistake found in them.</summary>
    public static (CliOptions? Options, IReadOnlyList<string> Errors) Parse(IReadOnlyList<string> args)
    {
        var options = new CliOptions();
        var errors = new List<string>();
        var seen = new HashSet<string>();

        for (var i = 0; i < args.Count; i++)
        {
            var name = args[i];
            string? value = null;

            // Accept "--solver=exhaustive" as well as "--solver exhaustive".
            if (name.StartsWith("--", StringComparison.Ordinal) && name.Contains('='))
            {
                var split = name.IndexOf('=', StringComparison.Ordinal);
                (name, value) = (name[..split], name[(split + 1)..]);
            }

            switch (name)
            {
                case "--help" or "-h":
                    options.ShowHelp = true;
                    break;

                case "--all":
                    options.ListAll = true;
                    break;

                case var _ when ValueOptions.Contains(name):
                    if (!seen.Add(name))
                    {
                        errors.Add($"{name} was given more than once.");
                    }

                    if (value is null && i + 1 < args.Count && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    {
                        value = args[++i];
                    }

                    if (string.IsNullOrWhiteSpace(value))
                    {
                        errors.Add($"{name} needs a value.");
                    }
                    else
                    {
                        options.Apply(name, value, errors);
                    }

                    break;

                default:
                    errors.Add($"Unknown option '{args[i]}'.");
                    break;
            }
        }

        return (errors.Count == 0 ? options : null, errors);
    }

    private void Apply(string name, string value, List<string> errors)
    {
        switch (name)
        {
            case "--pantry":
                PantryPath = value;
                break;

            case "--recipes":
                RecipesPath = value;
                break;

            case "--solver":
                if (SolverCatalog.Find(value) is { } solver)
                {
                    Solver = solver;
                }
                else
                {
                    errors.Add($"Unknown solver '{value}'. Choose one of: {string.Join(", ", SolverCatalog.All.Select(s => s.Name))}.");
                }

                break;

            case "--tie-break":
                if (TieBreakRules.Find(value) is { } rule)
                {
                    TieBreak = rule;
                }
                else
                {
                    errors.Add($"Unknown tie-break rule '{value}'. Choose one of: {string.Join(", ", TieBreakRules.All.Select(r => r.Name))}.");
                }

                break;

            case "--time-limit":
                if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds)
                    && seconds > 0
                    && seconds <= TimeSpan.MaxValue.TotalSeconds / 2
                    && TimeSpan.FromSeconds(seconds).TotalMilliseconds < int.MaxValue)
                {
                    TimeLimit = TimeSpan.FromSeconds(seconds);
                }
                else
                {
                    errors.Add("--time-limit must be a number of seconds above zero, such as 5 or 0.5.");
                }

                break;
        }
    }
}
