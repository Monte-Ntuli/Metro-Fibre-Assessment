using System.Collections.Immutable;

namespace RecipeOptimiser.Solvers.TieBreaks;

/// <summary>The tie-break rules on offer. Adding one here makes it available everywhere.</summary>
public static class TieBreakRules
{
    /// <summary>The rule used when none is chosen.</summary>
    public const string DefaultName = "fewest-leftovers";

    /// <summary>Every rule.</summary>
    public static ImmutableArray<ITieBreakRule> All { get; } =
        [new FewestLeftoversRule(), new MostVarietyRule(), new FewestDishesRule()];

    /// <summary>Finds a rule by name, ignoring letter case, or returns null.</summary>
    /// <param name="name">The rule name.</param>
    public static ITieBreakRule? Find(string name) =>
        All.FirstOrDefault(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase));
}
