using RecipeOptimiser.Domain.Feasibility;

namespace RecipeOptimiser.Solvers.TieBreaks;

/// <summary>Prefers the plan with the most different recipes.</summary>
public sealed class MostVarietyRule : ITieBreakRule
{
    /// <inheritdoc />
    public string Name => "most-variety";

    /// <inheritdoc />
    public int Compare(PlanEvaluation? x, PlanEvaluation? y) => y!.Plan.Counts.Count.CompareTo(x!.Plan.Counts.Count);
}
