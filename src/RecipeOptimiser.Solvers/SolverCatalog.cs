using System.Collections.Immutable;

namespace RecipeOptimiser.Solvers;

/// <summary>The solvers on offer. Adding one here makes it available everywhere.</summary>
public static class SolverCatalog
{
    /// <summary>The solver used when none is chosen.</summary>
    public const string DefaultName = "branch-and-bound";

    /// <summary>Every solver.</summary>
    public static ImmutableArray<IMealPlanSolver> All { get; } =
    [
        new BranchAndBoundSolver(),
        new DynamicProgrammingSolver(),
        new ExhaustiveSolver(),
        new GreedyBiggestDishSolver(),
        new GreedyRatioSolver(),
    ];

    /// <summary>Finds a solver by name, ignoring letter case, or returns null.</summary>
    /// <param name="name">The solver name.</param>
    public static IMealPlanSolver? Find(string name) =>
        All.FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));
}
