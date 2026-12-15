using RecipeOptimiser.Domain.Feasibility;

namespace RecipeOptimiser.Solvers.TieBreaks;

/// <summary>Prefers the plan with the fewest dishes to cook.</summary>
public sealed class FewestDishesRule : ITieBreakRule
{
    /// <inheritdoc />
    public string Name => "fewest-dishes";

    /// <inheritdoc />
    public int Compare(PlanEvaluation? x, PlanEvaluation? y) => Dishes(x!).CompareTo(Dishes(y!));

    private static long Dishes(PlanEvaluation plan) => plan.Plan.Counts.Values.Sum(c => (long)c);
}
