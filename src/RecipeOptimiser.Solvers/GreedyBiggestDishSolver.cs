using RecipeOptimiser.Domain;

namespace RecipeOptimiser.Solvers;

/// <summary>Greedy by size: cooks the dish that feeds the most people.</summary>
public sealed class GreedyBiggestDishSolver : GreedySolver
{
    /// <inheritdoc />
    public override string Name => "greedy-biggest-dish";

    /// <inheritdoc />
    protected override double Score(Recipe recipe) => recipe.Feeds;
}
