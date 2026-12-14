using RecipeOptimiser.Domain;

namespace RecipeOptimiser.Solvers;

/// <summary>
/// Tries every combination of recipe counts that the pantry can supply, and keeps every plan that
/// feeds the most people. It is the baseline the other solvers are tested against.
/// </summary>
/// <remarks>
/// <para>
/// Recipe <c>i</c> can be made at most <c>uᵢ</c> times, set by its scarcest ingredient. There are up
/// to <c>∏(uᵢ + 1)</c> combinations, and each step costs <c>O(m)</c> for <c>m</c> ingredients, so
/// the worst case is <c>O(m · ∏(uᵢ + 1))</c> time. Limiting each count to the stock that is left
/// skips infeasible combinations but does not change the worst case.
/// </para>
/// <para>
/// The product is exponential in the number of recipes: with a limit of 4 each, 6 recipes give
/// about 15,600 combinations, 20 give about 95 trillion. More stock raises every limit too.
/// </para>
/// </remarks>
public sealed class ExhaustiveSolver : IMealPlanSolver
{
    /// <inheritdoc />
    public string Name => "exhaustive";

    /// <inheritdoc />
    public bool IsExact => true;

    /// <inheritdoc />
    public SolverResult Solve(MealProblem problem, CancellationToken cancellationToken = default)
    {
        var search = new Search(problem, cancellationToken);
        search.Visit(0, 0);

        return SolverResult.Create(problem, search.Best, search.Plans, search.NodesVisited);
    }

    private sealed class Search
    {
        private readonly MealProblem _problem;
        private readonly CancellationToken _cancellationToken;
        private readonly int[] _remaining;
        private readonly int[] _counts;

        // For each recipe: the pantry positions it uses, and how much of each.
        private readonly (int Slot, int Quantity)[][] _needs;

        public Search(MealProblem problem, CancellationToken cancellationToken)
        {
            _problem = problem;
            _cancellationToken = cancellationToken;

            var stock = problem.Pantry.Stock;
            _remaining = [.. stock.Select(s => s.Quantity)];
            _counts = new int[problem.Recipes.Length];

            var slots = stock
                .Select((s, slot) => (s.Ingredient, slot))
                .ToDictionary(s => s.Ingredient, s => s.slot);

            _needs = [.. problem.Recipes.Select(r =>
                r.Ingredients.Select(i => (slots[i.Ingredient], i.Quantity)).ToArray())];
        }

        public long Best { get; private set; }

        public List<MealPlan> Plans { get; } = [];

        public long NodesVisited { get; private set; }

        public void Visit(int recipe, long peopleFed)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            NodesVisited++;

            if (recipe == _counts.Length)
            {
                Record(peopleFed);
                return;
            }

            var max = int.MaxValue;
            foreach (var (slot, quantity) in _needs[recipe])
            {
                max = Math.Min(max, _remaining[slot] / quantity);
            }

            // long, so the loop ends even when max is int.MaxValue.
            for (long count = 0; count <= max; count++)
            {
                _counts[recipe] = (int)count;
                Take(recipe, (int)count);
                Visit(recipe + 1, checked(peopleFed + count * _problem.Recipes[recipe].Feeds));
                Take(recipe, -(int)count);
            }
        }

        private void Take(int recipe, int count)
        {
            foreach (var (slot, quantity) in _needs[recipe])
            {
                _remaining[slot] -= quantity * count;
            }
        }

        private void Record(long peopleFed)
        {
            if (peopleFed < Best)
            {
                return;
            }

            if (peopleFed > Best)
            {
                Best = peopleFed;
                Plans.Clear();
            }

            Plans.Add(new MealPlan(_problem.Recipes.Select((r, i) => KeyValuePair.Create(r.Name, _counts[i]))));
        }
    }
}
