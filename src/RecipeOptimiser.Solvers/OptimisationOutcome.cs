using System.Collections.Immutable;
using RecipeOptimiser.Domain.Feasibility;
using RecipeOptimiser.Solvers.Explanations;

namespace RecipeOptimiser.Solvers;

/// <summary>A solved problem with a recommendation.</summary>
/// <param name="Plans">The plans found, the recommended one first.</param>
/// <param name="IsOptimal">Whether an exact solver found them.</param>
/// <param name="Explanation">The recommended plan in plain language.</param>
/// <param name="SolveTime">How long the chosen solver took, not counting the explanation.</param>
/// <param name="NodesVisited">Search steps the solver took.</param>
public sealed record OptimisationOutcome(
    ImmutableArray<PlanEvaluation> Plans,
    bool IsOptimal,
    PlanExplanation Explanation,
    TimeSpan SolveTime,
    long NodesVisited);
