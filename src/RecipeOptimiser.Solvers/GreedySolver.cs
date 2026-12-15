using RecipeOptimiser.Domain;

namespace RecipeOptimiser.Solvers;

/// <summary>
/// Repeatedly cooks the best remaining dish by a simple rule, never going back on a choice.
/// </summary>
/// <remarks>
/// <para>
/// A greedy solver is fast, <c>O(n log n + n · m)</c> for <c>n</c> recipes and <c>m</c>
/// ingredients, but it can miss the maximum: an early choice may use stock that two later dishes
/// would have used better. Nothing in its answer shows whether it did, so it has to be checked
/// against an exact solver. It returns one plan, not every plan with the same total.
/// </para>
/// <para>Recipes that score the same are taken in the order they are listed.</para>
/// </remarks>
public abstract class GreedySolver : IMealPlanSolver
{
    private protected GreedySolver()
    {
    }

    /// <inheritdoc />
    public abstract string Name { get; }

    /// <inheritdoc />
    public bool IsExact => false;

    /// <inheritdoc />
    public SolverResult Solve(MealProblem problem, CancellationToken cancellationToken = default)
    {
        var stock = new StockTracker(problem);
        var counts = new int[problem.Recipes.Length];
        long peopleFed = 0;
        long nodesVisited = 0;

        // A recipe's score never changes, and stock only falls, so cooking the best dish
        // repeatedly is the same as making each recipe as often as possible, best first.
        // OrderByDescending is stable, which gives the documented order for equal scores.
        foreach (var recipe in Enumerable.Range(0, counts.Length)
            .OrderByDescending(i => Score(problem.Recipes[i])))
        {
            cancellationToken.ThrowIfCancellationRequested();
            nodesVisited++;

            var count = stock.MaxCount(recipe);
            stock.Take(recipe, count);
            counts[recipe] = count;
            peopleFed = checked(peopleFed + (long)count * problem.Recipes[recipe].Feeds);
        }

        var plan = new MealPlan(problem.Recipes.Select((r, i) => KeyValuePair.Create(r.Name, counts[i])));

        return SolverResult.Create(problem, peopleFed, [plan], nodesVisited);
    }

    /// <summary>How attractive a recipe is. Higher scores are cooked first.</summary>
    /// <param name="recipe">The recipe to score.</param>
    protected abstract double Score(Recipe recipe);
}
