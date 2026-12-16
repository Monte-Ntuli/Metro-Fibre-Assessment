using BenchmarkDotNet.Attributes;
using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Seeding;
using RecipeOptimiser.Solvers;

namespace RecipeOptimiser.Benchmarks;

/// <summary>
/// Every solver on the reference problem and on one larger problem per dimension, each sized so
/// that every exact solver still finishes.
/// </summary>
[MemoryDiagnoser]
public class SolverBenchmarks
{
    private MealProblem _problem = null!;
    private IMealPlanSolver _solver = null!;

    [Params("Reference", "15 recipes", "30 ingredients", "Stock of 80")]
    public string Problem { get; set; } = "";

    // Read from the catalogue, so a new solver is benchmarked without changing this class.
    [ParamsSource(nameof(Solvers))]
    public string Solver { get; set; } = "";

    public static IEnumerable<string> Solvers => SolverCatalog.All.Select(s => s.Name);

    [GlobalSetup]
    public void Setup()
    {
        _solver = SolverCatalog.Find(Solver)!;
        _problem = Problem switch
        {
            "Reference" => SeedDataLoader.Load(
                Path.Combine(AppContext.BaseDirectory, "data", "recipes.json"),
                Path.Combine(AppContext.BaseDirectory, "data", "pantry.json")),
            "15 recipes" => ProblemGenerator.Create(recipes: 15, ingredients: 6, stock: 12, seed: 1),
            "30 ingredients" => ProblemGenerator.Create(recipes: 10, ingredients: 30, stock: 12, seed: 1),
            "Stock of 80" => ProblemGenerator.Create(recipes: 6, ingredients: 4, stock: 80, seed: 1),
            _ => throw new InvalidOperationException($"Unknown problem '{Problem}'."),
        };
    }

    [Benchmark]
    public SolverResult Solve() => _solver.Solve(_problem);
}
