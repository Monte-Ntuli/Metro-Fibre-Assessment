using RecipeOptimiser.Domain.Feasibility;

namespace RecipeOptimiser.Solvers.TieBreaks;

/// <summary>Prefers the plan that leaves the fewest ingredient units, each unit counting the same.</summary>
public sealed class FewestLeftoversRule : ITieBreakRule
{
    /// <inheritdoc />
    public string Name => "fewest-leftovers";

    /// <inheritdoc />
    public int Compare(PlanEvaluation? x, PlanEvaluation? y) => Leftover(x!).CompareTo(Leftover(y!));

    private static Int128 Leftover(PlanEvaluation plan) =>
        plan.Ingredients.Aggregate((Int128)0, (total, i) => total + i.Leftover);
}
