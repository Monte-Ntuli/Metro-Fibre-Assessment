using RecipeOptimiser.Domain;

namespace RecipeOptimiser.Solvers;

/// <summary>
/// Greedy by efficiency: cooks the dish that feeds the most people per unit of ingredient.
/// </summary>
/// <remarks>
/// Every unit counts the same, however scarce that ingredient is, which is one reason the rule
/// can go wrong.
/// </remarks>
public sealed class GreedyRatioSolver : GreedySolver
{
    /// <inheritdoc />
    public override string Name => "greedy-ratio";

    /// <inheritdoc />
    protected override double Score(Recipe recipe) =>
        recipe.Feeds / recipe.Ingredients.Sum(i => (double)i.Quantity);
}
