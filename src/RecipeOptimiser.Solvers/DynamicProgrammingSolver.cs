using RecipeOptimiser.Domain;

namespace RecipeOptimiser.Solvers;

/// <summary>
/// Works out, once for each situation, the most people the remaining recipes can feed from the
/// remaining stock, then follows those answers to list every optimal plan.
/// </summary>
/// <remarks>
/// <para>
/// A state is the next recipe to decide, <c>i</c>, and the stock left, <c>s</c>:
/// <c>f(i, s) = max over c of (c × fᵢ + f(i + 1, s − c × aᵢ))</c>, for every count <c>c</c> the
/// stock allows. Different choices that leave the same stock share one answer.
/// </para>
/// <para>
/// There are at most <c>n × ∏(bⱼ + 1)</c> states, over the ingredients that recipes use, and each
/// tries at most <c>u + 1</c> counts. Time is therefore polynomial in the quantities but
/// exponential in the number of ingredients: the reference stock allows about 175,000 stock
/// vectors, while 20 ingredients with 10 units each allow about 7 × 10²⁰. The search stops with
/// <see cref="SolverLimitExceededException"/> once it has remembered too many states.
/// </para>
/// </remarks>
public sealed class DynamicProgrammingSolver : IMealPlanSolver
{
    /// <summary>The default number of states remembered before giving up.</summary>
    public const int DefaultMaxStates = 2_000_000;

    private readonly int _maxStates;

    /// <summary>Creates the solver with the default state limit.</summary>
    public DynamicProgrammingSolver()
        : this(DefaultMaxStates)
    {
    }

    /// <summary>Creates the solver.</summary>
    /// <param name="maxStates">States to remember before giving up. Must be positive.</param>
    public DynamicProgrammingSolver(int maxStates)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxStates);
        _maxStates = maxStates;
    }

    /// <inheritdoc />
    public string Name => "dynamic-programming";

    /// <inheritdoc />
    public bool IsExact => true;

    /// <inheritdoc />
    public SolverResult Solve(MealProblem problem, CancellationToken cancellationToken = default)
    {
        var search = new Search(problem, _maxStates, cancellationToken);
        var best = search.Value(0);
        search.Collect(0, best);

        return SolverResult.Create(problem, best, search.Plans, search.NodesVisited);
    }

    private sealed class Search
    {
        private readonly MealProblem _problem;
        private readonly int _maxStates;
        private readonly CancellationToken _cancellationToken;
        private readonly StockTracker _stock;
        private readonly int[] _counts;
        private readonly Dictionary<(int Recipe, UInt128 Stock), long> _memo = [];

        // Turns the stock left into one number: each ingredient is a digit in base (stock + 1).
        private readonly UInt128[] _placeValues;

        public Search(MealProblem problem, int maxStates, CancellationToken cancellationToken)
        {
            _problem = problem;
            _maxStates = maxStates;
            _cancellationToken = cancellationToken;
            _stock = new StockTracker(problem);
            _counts = new int[problem.Recipes.Length];
            _placeValues = PlaceValues(_stock);
        }

        public List<MealPlan> Plans { get; } = [];

        public long NodesVisited { get; private set; }

        /// <summary>The most people recipes from this one on can feed with the stock left.</summary>
        public long Value(int recipe)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            NodesVisited++;

            if (recipe == _counts.Length)
            {
                return 0;
            }

            var feeds = (long)_problem.Recipes[recipe].Feeds;
            var max = _stock.MaxCount(recipe);

            // The last recipe is simply made as often as possible: not worth remembering.
            if (recipe == _counts.Length - 1)
            {
                return max * feeds;
            }

            var key = (recipe, Key());
            if (_memo.TryGetValue(key, out var known))
            {
                return known;
            }

            long best = 0;

            // long, so the loop ends even when max is int.MaxValue.
            for (long count = 0; count <= max; count++)
            {
                _stock.Take(recipe, (int)count);
                best = Math.Max(best, checked(count * feeds + Value(recipe + 1)));
                _stock.Take(recipe, -(int)count);
            }

            if (_memo.Count >= _maxStates)
            {
                throw new SolverLimitExceededException(
                    $"Dynamic programming needs more than {_maxStates:N0} states for this problem.");
            }

            _memo[key] = best;
            return best;
        }

        /// <summary>Records every way of reaching <paramref name="target"/> from here.</summary>
        public void Collect(int recipe, long target)
        {
            if (recipe == _counts.Length)
            {
                if (Plans.Count == SolverLimits.MaxOptimalPlans)
                {
                    throw SolverLimits.TooManyPlans();
                }

                Plans.Add(new MealPlan(
                    _problem.Recipes.Select((r, i) => KeyValuePair.Create(r.Name, _counts[i]))));
                return;
            }

            var feeds = (long)_problem.Recipes[recipe].Feeds;
            var max = _stock.MaxCount(recipe);

            // Counts in ascending order, so plans are listed as the exhaustive solver lists them.
            for (long count = 0; count <= max; count++)
            {
                _cancellationToken.ThrowIfCancellationRequested();
                _counts[recipe] = (int)count;
                _stock.Take(recipe, (int)count);

                var rest = target - count * feeds;
                if (Value(recipe + 1) == rest)
                {
                    Collect(recipe + 1, rest);
                }

                _stock.Take(recipe, -(int)count);
            }
        }

        private UInt128 Key()
        {
            UInt128 key = 0;
            for (var slot = 0; slot < _placeValues.Length; slot++)
            {
                key += _placeValues[slot] * (uint)_stock.Remaining[slot];
            }

            return key;
        }

        private static UInt128[] PlaceValues(StockTracker stock)
        {
            var values = new UInt128[stock.Remaining.Length];
            UInt128 next = 1;

            // Ingredients no recipe uses never change, so they are left out of the key.
            foreach (var slot in stock.Needs.SelectMany(needs => needs.Select(n => n.Slot)).Distinct())
            {
                values[slot] = next;

                try
                {
                    next = checked(next * ((UInt128)stock.Remaining[slot] + 1));
                }
                catch (OverflowException)
                {
                    throw new SolverLimitExceededException(
                        "The stock is too large for dynamic programming to tell states apart.");
                }
            }

            return values;
        }
    }
}
