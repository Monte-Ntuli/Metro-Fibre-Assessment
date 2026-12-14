using RecipeOptimiser.Domain.Feasibility;

namespace RecipeOptimiser.Solvers.TieBreaks;

/// <summary>Says which of two plans feeding the same number of people is preferred.</summary>
public interface ITieBreakRule : IComparer<PlanEvaluation>
{
    /// <summary>The name used to choose this rule, such as <c>fewest-leftovers</c>.</summary>
    string Name { get; }
}
