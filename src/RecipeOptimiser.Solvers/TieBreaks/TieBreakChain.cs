using System.Collections.Immutable;
using RecipeOptimiser.Domain.Feasibility;

namespace RecipeOptimiser.Solvers.TieBreaks;

/// <summary>Applies several rules in turn, each deciding only what the earlier ones left level.</summary>
public sealed class TieBreakChain : ITieBreakRule
{
    private readonly ImmutableArray<ITieBreakRule> _rules;

    /// <summary>Creates a chain.</summary>
    /// <param name="rules">The rules, most important first.</param>
    public TieBreakChain(params IEnumerable<ITieBreakRule> rules) => _rules = [.. rules];

    /// <inheritdoc />
    public string Name => string.Join(",", _rules.Select(r => r.Name));

    /// <inheritdoc />
    public int Compare(PlanEvaluation? x, PlanEvaluation? y) =>
        _rules.Select(r => r.Compare(x, y)).FirstOrDefault(result => result != 0);
}
