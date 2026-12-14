using RecipeOptimiser.Domain;

namespace RecipeOptimiser.Solvers;

/// <summary>
/// Depth-first search that skips every branch which cannot reach the best total found so far.
/// Branches that could only tie it are kept, so every optimal plan is returned.
/// </summary>
/// <remarks>
/// <para>
/// At each node the bound is an optimistic count of the extra people the undecided recipes could
/// feed. For one ingredient <c>j</c>, with <c>bⱼ</c> units left:
/// </para>
/// <list type="bullet">
/// <item>
/// Recipes that use <c>j</c> share those units, so together they feed at most
/// <c>bⱼ × max(fᵢ / aᵢⱼ)</c>, the best feeds-per-unit ratio.
/// </item>
/// <item>
/// Recipes that do not use <c>j</c> are not limited by it, so each is counted at its own maximum,
/// <c>fᵢ × uᵢ</c>.
/// </item>
/// </list>
/// <para>
/// No plan can beat either part, so their sum never underestimates. That holds for every
/// ingredient, so the smallest sum is used. Leaving out the second part would be wrong: with no
/// lettuce left, a pie can still be cooked.
/// </para>
/// <para>
/// The worst case is still exponential, as for the exhaustive search: pruning only helps as much
/// as the bound is tight.
/// </para>
/// </remarks>
public sealed class BranchAndBoundSolver : IMealPlanSolver
{
    /// <inheritdoc />
    public string Name => "branch-and-bound";

    /// <inheritdoc />
    public bool IsExact => true;

    /// <inheritdoc />
    public SolverResult Solve(MealProblem problem, CancellationToken cancellationToken = default)
    {
        var search = new Search(problem, cancellationToken);
        search.Visit(0, 0);

        return SolverResult.Create(problem, search.Best, search.SortedPlans(), search.NodesVisited);
    }

    private sealed class Search
    {
        private readonly MealProblem _problem;
        private readonly CancellationToken _cancellationToken;
        private readonly StockTracker _stock;
        private readonly int[] _counts;
        private readonly List<int[]> _plans = [];

        // The order recipes are decided in: biggest first, to find a high total early.
        private readonly int[] _order;

        // _uses[recipe][slot] is how much of an ingredient a recipe needs, or zero.
        private readonly int[][] _uses;

        public Search(MealProblem problem, CancellationToken cancellationToken)
        {
            _problem = problem;
            _cancellationToken = cancellationToken;
            _stock = new StockTracker(problem);
            _counts = new int[problem.Recipes.Length];

            _order = [.. Enumerable.Range(0, problem.Recipes.Length)
                .OrderByDescending(i => problem.Recipes[i].Feeds)];

            _uses = [.. _stock.Needs.Select(needs =>
            {
                var uses = new int[_stock.Remaining.Length];
                foreach (var (slot, quantity) in needs)
                {
                    uses[slot] = quantity;
                }

                return uses;
            })];
        }

        public long Best { get; private set; }

        public long NodesVisited { get; private set; }

        /// <summary>The optimal plans, in the same order as the exhaustive solver lists them.</summary>
        public IEnumerable<MealPlan> SortedPlans()
        {
            _plans.Sort((a, b) => a.AsSpan().SequenceCompareTo(b));

            return _plans.Select(counts =>
                new MealPlan(_problem.Recipes.Select((r, i) => KeyValuePair.Create(r.Name, counts[i]))));
        }

        public void Visit(int depth, long peopleFed)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            NodesVisited++;

            if (depth == _order.Length)
            {
                Record(peopleFed);
                return;
            }

            // Strictly less: a branch that can still tie the best must be searched.
            if (peopleFed + UpperBound(depth) < Best)
            {
                return;
            }

            var recipe = _order[depth];

            // Largest count first, so good plans are found early and more can be pruned.
            for (var count = _stock.MaxCount(recipe); count >= 0; count--)
            {
                _counts[recipe] = count;
                _stock.Take(recipe, count);
                Visit(depth + 1, checked(peopleFed + (long)count * _problem.Recipes[recipe].Feeds));
                _stock.Take(recipe, -count);
            }
        }

        private Int128 UpperBound(int depth)
        {
            // Every undecided recipe at its own maximum, ignoring that they share ingredients.
            Int128 bound = 0;
            for (var d = depth; d < _order.Length; d++)
            {
                bound += Alone(_order[d]);
            }

            for (var slot = 0; slot < _stock.Remaining.Length; slot++)
            {
                Int128 others = 0;
                long shared = 0;

                for (var d = depth; d < _order.Length; d++)
                {
                    var recipe = _order[d];
                    var quantity = _uses[recipe][slot];

                    if (quantity == 0)
                    {
                        others += Alone(recipe);
                    }
                    else
                    {
                        // Largest floor(left × feeds / quantity). Both factors fit in an int.
                        shared = Math.Max(
                            shared,
                            (long)_stock.Remaining[slot] * _problem.Recipes[recipe].Feeds / quantity);
                    }
                }

                bound = Int128.Min(bound, shared + others);
            }

            return bound;
        }

        private long Alone(int recipe) => (long)_stock.MaxCount(recipe) * _problem.Recipes[recipe].Feeds;

        private void Record(long peopleFed)
        {
            if (peopleFed < Best)
            {
                return;
            }

            if (peopleFed > Best)
            {
                Best = peopleFed;
                _plans.Clear();
            }

            _plans.Add([.. _counts]);
        }
    }
}
