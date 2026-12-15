using System.Collections.Immutable;
using System.Diagnostics;
using RecipeOptimiser.Domain;
using RecipeOptimiser.Solvers.Explanations;
using RecipeOptimiser.Solvers.TieBreaks;

namespace RecipeOptimiser.Solvers;

/// <summary>Solves, picks and explains. The API and command-line tool both go through here.</summary>
public static class MealPlanOptimiser
{
    /// <summary>Finds the recommended plan for a problem.</summary>
    /// <param name="problem">The recipes and pantry.</param>
    /// <param name="solver">The solver to use.</param>
    /// <param name="tieBreak">How to choose between tied plans.</param>
    /// <param name="cancellationToken">Stops work that is taking too long.</param>
    /// <exception cref="SolverLimitExceededException">The problem is too large for the solver.</exception>
    /// <exception cref="OperationCanceledException">Cancelled before a plan was found.</exception>
    public static OptimisationOutcome Optimise(
        MealProblem problem,
        IMealPlanSolver solver,
        ITieBreakRule tieBreak,
        CancellationToken cancellationToken = default)
    {
        var timer = Stopwatch.StartNew();
        var result = solver.Solve(problem, cancellationToken);
        timer.Stop();

        var plans = TieBreaker.Rank(problem, result, tieBreak);
        var explanation = PlanExplainer.Explain(
            problem,
            plans[0],
            solver.IsExact,
            solver.IsExact ? TryExtraUnitGains(problem, solver, cancellationToken) : []);

        return new OptimisationOutcome(plans, solver.IsExact, explanation, timer.Elapsed, result.NodesVisited);
    }

    // The gains are a bonus: a problem solved but too costly to re-solve still gets its plan.
    private static ImmutableArray<ExtraUnitGain> TryExtraUnitGains(
        MealProblem problem, IMealPlanSolver solver, CancellationToken cancellationToken)
    {
        try
        {
            return PlanExplainer.ExtraUnitGains(problem, solver, cancellationToken);
        }
        catch (Exception exception) when (exception is SolverLimitExceededException or OperationCanceledException)
        {
            return [];
        }
    }
}
