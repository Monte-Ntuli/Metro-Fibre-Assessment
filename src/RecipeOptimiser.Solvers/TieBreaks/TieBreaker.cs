using System.Collections.Immutable;
using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Feasibility;

namespace RecipeOptimiser.Solvers.TieBreaks;

/// <summary>Puts a solver's tied plans in order of preference.</summary>
public static class TieBreaker
{
    /// <summary>
    /// Returns every plan of a result, preferred first. Plans the rule cannot separate keep the
    /// order the solver listed them in, so the choice is the same on every run.
    /// </summary>
    /// <param name="problem">The problem that was solved.</param>
    /// <param name="result">The solver's result.</param>
    /// <param name="rule">The rule to apply.</param>
    public static ImmutableArray<PlanEvaluation> Rank(MealProblem problem, SolverResult result, ITieBreakRule rule) =>
        [.. result.Plans.Select(p => PlanEvaluator.Evaluate(problem, p)).Order(rule)];
}
