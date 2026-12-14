using RecipeOptimiser.Domain;

namespace RecipeOptimiser.Solvers;

/// <summary>The stock left while a search adds and removes dishes. Shared by the searching solvers.</summary>
internal sealed class StockTracker
{
    public StockTracker(MealProblem problem)
    {
        Remaining = [.. problem.Pantry.Stock.Select(s => s.Quantity)];

        var slots = problem.Pantry.Stock
            .Select((s, slot) => (s.Ingredient, slot))
            .ToDictionary(s => s.Ingredient, s => s.slot);

        Needs = [.. problem.Recipes.Select(r =>
            r.Ingredients.Select(i => (slots[i.Ingredient], i.Quantity)).ToArray())];
    }

    /// <summary>Units left of each ingredient, in pantry order.</summary>
    public int[] Remaining { get; }

    /// <summary>For each recipe: the pantry positions it uses, and how much of each.</summary>
    public (int Slot, int Quantity)[][] Needs { get; }

    /// <summary>How many more times a recipe can be made from the stock left.</summary>
    public int MaxCount(int recipe)
    {
        var max = int.MaxValue;
        foreach (var (slot, quantity) in Needs[recipe])
        {
            max = Math.Min(max, Remaining[slot] / quantity);
        }

        return max;
    }

    /// <summary>Uses the stock for a recipe made <paramref name="count"/> times; negative puts it back.</summary>
    public void Take(int recipe, int count)
    {
        foreach (var (slot, quantity) in Needs[recipe])
        {
            Remaining[slot] -= quantity * count;
        }
    }
}
