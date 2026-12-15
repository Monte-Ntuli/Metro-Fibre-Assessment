using RecipeOptimiser.Domain;

namespace RecipeOptimiser.Solvers;

/// <summary>Finds meal plans that feed as many people as possible.</summary>
public interface IMealPlanSolver
{
    /// <summary>The name used to choose this solver, such as <c>exhaustive</c>.</summary>
    string Name { get; }

    /// <summary>Whether the solver is guaranteed to reach the true maximum.</summary>
    bool IsExact { get; }

    /// <summary>Solves a problem.</summary>
    /// <param name="problem">The recipes and pantry.</param>
    /// <param name="cancellationToken">Stops a search that is taking too long.</param>
    /// <exception cref="OperationCanceledException">The search was cancelled.</exception>
    SolverResult Solve(MealProblem problem, CancellationToken cancellationToken = default);
}
