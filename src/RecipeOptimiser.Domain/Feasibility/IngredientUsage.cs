namespace RecipeOptimiser.Domain.Feasibility;

/// <summary>How much of one ingredient a meal plan needs, compared with what is in stock.</summary>
/// <param name="Ingredient">The ingredient.</param>
/// <param name="Available">Units in the pantry.</param>
/// <param name="Used">Units the plan needs, which can be more than are available.</param>
public sealed record IngredientUsage(Ingredient Ingredient, int Available, long Used)
{
    /// <summary>Units still in stock after cooking the plan; zero if the ingredient runs short.</summary>
    public long Leftover => Math.Max(0, Available - Used);

    /// <summary>Units missing to cook the plan; zero if there is enough.</summary>
    public long Shortfall => Math.Max(0, Used - Available);
}
