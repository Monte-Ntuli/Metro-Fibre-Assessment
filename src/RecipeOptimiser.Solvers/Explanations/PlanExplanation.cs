using System.Collections.Immutable;
using RecipeOptimiser.Domain;

namespace RecipeOptimiser.Solvers.Explanations;

/// <summary>One dish in a plan.</summary>
/// <param name="Recipe">The recipe name.</param>
/// <param name="Count">How many to make.</param>
/// <param name="PeopleFed">People fed by all of them together.</param>
public sealed record DishSummary(string Recipe, int Count, long PeopleFed);

/// <summary>What one more unit of an ingredient would be worth.</summary>
/// <param name="Ingredient">The ingredient.</param>
/// <param name="ExtraPeopleFed">How many more people could be fed with one more unit.</param>
public sealed record ExtraUnitGain(Ingredient Ingredient, long ExtraPeopleFed);

/// <summary>A plan turned into a decision a cook can act on.</summary>
public sealed class PlanExplanation
{
    internal PlanExplanation()
    {
    }

    /// <summary>What to cook, in the order the recipes are listed.</summary>
    public required ImmutableArray<DishSummary> Dishes { get; init; }

    /// <summary>Ingredients left after cooking, with their amounts.</summary>
    public required ImmutableArray<IngredientQuantity> Leftovers { get; init; }

    /// <summary>Ingredients that were in stock and are all used by this plan.</summary>
    public required ImmutableArray<Ingredient> UsedUp { get; init; }

    /// <summary>
    /// The value of one more unit of each ingredient, or empty if it was not worked out.
    /// </summary>
    public required ImmutableArray<ExtraUnitGain> ExtraUnitGains { get; init; }

    /// <summary>
    /// The binding constraint: the ingredients of which one more unit would feed more people. If
    /// no single unit would help, or that was not worked out, the ingredients that are used up.
    /// </summary>
    public required ImmutableArray<Ingredient> Limiting { get; init; }

    /// <summary>The explanation in plain language, one sentence or item per line.</summary>
    public required string Text { get; init; }
}
