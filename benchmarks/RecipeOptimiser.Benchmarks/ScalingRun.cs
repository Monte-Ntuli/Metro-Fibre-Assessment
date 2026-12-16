using System.Diagnostics;
using System.Globalization;
using RecipeOptimiser.Domain;
using RecipeOptimiser.Solvers;

namespace RecipeOptimiser.Benchmarks;

/// <summary>
/// Grows the problem one dimension at a time and reports how long each solver takes, or why it gave
/// up. BenchmarkDotNet cannot show this: it only times work that finishes.
/// </summary>
public static class ScalingRun
{
    private const int Seeds = 5;
    private static readonly TimeSpan Cutoff = TimeSpan.FromSeconds(10);

    private sealed record Size(int Recipes, int Ingredients, int Stock);

    public static int Run()
    {
        WarmUp();

        Axis("More recipes (6 ingredients, 12 of each in stock)", "Recipes",
            [6, 10, 15, 20, 25, 30, 40, 50, 60], n => new(n, 6, 12));
        Axis("More ingredients (10 recipes, 12 of each in stock)", "Ingredients",
            [3, 4, 6, 8, 10, 15, 20, 30], n => new(10, n, 12));
        Axis("Bigger quantities (6 recipes, 4 ingredients)", "Stock of each",
            [10, 20, 40, 80, 160, 320, 640, 2560, 10240, 40960], n => new(6, 4, n));

        return 0;
    }

    private static void WarmUp()
    {
        var problem = ProblemGenerator.Create(6, 6, 12, seed: 0);
        for (var i = 0; i < 20; i++)
        {
            foreach (var solver in SolverCatalog.All)
            {
                solver.Solve(problem);
            }
        }
    }

    private static void Axis(string title, string label, int[] values, Func<int, Size> size)
    {
        var solvers = SolverCatalog.All.Where(s => s.IsExact).ToArray();
        var givenUp = new HashSet<string>();

        Console.WriteLine($"\n### {title}\n");
        Console.WriteLine($"| {label} | {string.Join(" | ", solvers.Select(s => s.Name))} |");
        Console.WriteLine($"|---:|{string.Concat(solvers.Select(_ => "---:|"))}");

        foreach (var value in values)
        {
            var s = size(value);
            var problems = Enumerable.Range(1, Seeds)
                .Select(seed => ProblemGenerator.Create(s.Recipes, s.Ingredients, s.Stock, seed))
                .ToArray();
            var maxima = new long?[Seeds];

            var cells = solvers.Select(solver =>
            {
                if (givenUp.Contains(solver.Name))
                {
                    return "not run";
                }

                var (cell, finished) = Measure(solver, problems, maxima);
                if (finished == 0)
                {
                    givenUp.Add(solver.Name);
                }

                return cell;
            }).ToArray();

            Console.WriteLine($"| {value} | {string.Join(" | ", cells)} |");
        }
    }

    private static (string Cell, int Finished) Measure(
        IMealPlanSolver solver, MealProblem[] problems, long?[] maxima)
    {
        var times = new List<TimeSpan>();
        var failures = new Dictionary<string, int>();

        for (var i = 0; i < problems.Length; i++)
        {
            GC.Collect();
            using var timeout = new CancellationTokenSource(Cutoff);
            var clock = Stopwatch.StartNew();

            try
            {
                var result = solver.Solve(problems[i], timeout.Token);
                times.Add(clock.Elapsed);

                // A fast wrong answer is worthless, so solvers that finish must agree.
                maxima[i] ??= result.PeopleFed;
                if (maxima[i] != result.PeopleFed)
                {
                    throw new InvalidDataException(
                        $"{solver.Name} fed {result.PeopleFed}, but another exact solver fed {maxima[i]}.");
                }
            }
            catch (OperationCanceledException)
            {
                Count("timed out");
            }
            catch (SolverLimitExceededException e)
            {
                Count(e.Message.StartsWith("More than", StringComparison.Ordinal) ? "too many ties" : "state limit");
            }
        }

        var failed = string.Join(", ", failures.Select(f => $"{f.Value} {f.Key}"));
        if (times.Count == 0)
        {
            return (failed, 0);
        }

        times.Sort();
        var median = Format(times[times.Count / 2]);
        return (failures.Count == 0 ? median : $"{median} ({failed})", times.Count);

        void Count(string reason) => failures[reason] = failures.GetValueOrDefault(reason) + 1;
    }

    private static string Format(TimeSpan time) => time.TotalMilliseconds switch
    {
        < 1 => string.Create(CultureInfo.InvariantCulture, $"{time.TotalMicroseconds:N0} µs"),
        < 1000 => string.Create(CultureInfo.InvariantCulture, $"{time.TotalMilliseconds:N0} ms"),
        _ => string.Create(CultureInfo.InvariantCulture, $"{time.TotalSeconds:N1} s"),
    };
}
