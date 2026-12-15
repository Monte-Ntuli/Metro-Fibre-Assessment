using System.Collections.Immutable;
using System.Text;
using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Feasibility;
using RecipeOptimiser.Solvers.TieBreaks;

namespace RecipeOptimiser.Solvers;

/// <summary>
/// Finds the plan that feeds exactly a requested number of people, or, when that is impossible
/// with the stock, the plan that comes closest.
/// </summary>
/// <remarks>
/// <para>
/// First the true maximum is found with <see cref="BranchAndBoundSolver"/>. A target at or above it
/// can only be met by the best plans, so they are the answer, and the target is met only if it
/// equals the maximum.
/// </para>
/// <para>
/// A target below the maximum is searched for by trying every count of every recipe, as the
/// exhaustive solver does, keeping the plans whose total is nearest the target. A tie in distance
/// goes to the lower total, so the cook never makes more than is asked when it can be avoided.
/// Two cuts keep this fast:
/// </para>
/// <list type="bullet">
/// <item>
/// Counts are tried upwards, so as soon as one overshoots the target by more than the best
/// distance found, it and every larger count of that recipe are skipped.
/// </item>
/// <item>
/// If the people already fed plus every undecided recipe at its own maximum (ignoring that they
/// share ingredients) still falls short by more than the best distance, the branch is dropped.
/// </item>
/// </list>
/// <para>
/// Neither cut changes the worst case, which is that of the exhaustive solver, so the API's time
/// limit applies. Plans with the same total are all kept (up to
/// <see cref="SolverLimits.MaxOptimalPlans"/>) and ranked by the chosen tie-break rule.
/// </para>
/// </remarks>
public static class TargetPeopleFinder
{
    /// <summary>Finds the plan for a number of people.</summary>
    /// <param name="problem">The recipes and pantry.</param>
    /// <param name="target">How many people to feed.</param>
    /// <param name="tieBreak">How to choose between plans that feed the same number.</param>
    /// <param name="cancellationToken">Stops work that is taking too long.</param>
    /// <exception cref="ArgumentOutOfRangeException">The target is negative.</exception>
    /// <exception cref="SolverLimitExceededException">Too many plans tie to list.</exception>
    /// <exception cref="OperationCanceledException">Cancelled before a plan was found.</exception>
    public static TargetOutcome Find(
        MealProblem problem, long target, ITieBreakRule tieBreak, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target);

        var timer = System.Diagnostics.Stopwatch.StartNew();
        var maximum = new BranchAndBoundSolver().Solve(problem, cancellationToken);

        SolverResult chosen;
        long nodes = maximum.NodesVisited;

        if (target >= maximum.PeopleFed)
        {
            chosen = maximum;
        }
        else
        {
            var search = new Search(problem, target, cancellationToken);
            search.Visit(0, 0);
            nodes += search.NodesVisited;
            chosen = SolverResult.Create(
                problem, search.Plans.Total, search.Plans.ToPlans(problem), search.NodesVisited);
        }

        timer.Stop();

        var plans = TieBreaker.Rank(problem, chosen, tieBreak);

        return new TargetOutcome(
            target,
            maximum.PeopleFed,
            chosen.PeopleFed,
            plans,
            Describe(problem, plans[0], target, maximum.PeopleFed),
            timer.Elapsed,
            nodes);
    }

    private static string Describe(MealProblem problem, PlanEvaluation plan, long target, long maximum)
    {
        var text = new StringBuilder();

        if (plan.PeopleFed == target)
        {
            text.AppendLine($"This plan feeds exactly {People(target)}.");
        }
        else if (target > maximum)
        {
            text.AppendLine(
                $"This stock cannot feed {People(target)}. The most it can feed is {People(maximum)}, "
                + "and this plan does that.");
        }
        else
        {
            text.AppendLine(
                $"No plan feeds exactly {People(target)} with this stock. The closest is {People(plan.PeopleFed)}"
                + $" (the most possible is {People(maximum)}).");
        }

        var dishes = problem.Recipes.Where(r => plan.Plan.CountOf(r.Name) > 0).ToArray();

        if (dishes.Length == 0)
        {
            text.AppendLine("Nothing is cooked.");
        }
        else
        {
            text.AppendLine("Cook:");
            foreach (var recipe in dishes)
            {
                var count = plan.Plan.CountOf(recipe.Name);
                text.AppendLine($"- {count} × {recipe.Name}, feeding {People((long)count * recipe.Feeds)}");
            }
        }

        var leftovers = plan.Ingredients.Where(i => i.Leftover > 0).ToArray();
        text.Append(leftovers.Length == 0
            ? "Nothing is left over."
            : $"Left over: {string.Join(", ", leftovers.Select(l => $"{l.Leftover} {l.Ingredient}"))}.");

        return text.ToString();
    }

    private static string People(long count) => count == 1 ? "1 person" : $"{count:N0} people";

    /// <summary>The plans nearest the target, all with the same total.</summary>
    private sealed class Closest
    {
        private readonly long _target;
        private readonly List<int[]> _counts = [];
        private bool _tooMany;

        public Closest(long target) => _target = target;

        public long Total { get; private set; } = long.MaxValue;

        public long Distance { get; private set; } = long.MaxValue;

        public void Offer(long total, int[] counts)
        {
            var distance = Math.Abs(total - _target);

            // Nearer wins; at the same distance, the lower total.
            if (distance > Distance || (distance == Distance && total > Total))
            {
                return;
            }

            if (distance < Distance || total < Total)
            {
                Distance = distance;
                Total = total;
                _counts.Clear();
                _tooMany = false;
            }

            if (_counts.Count == SolverLimits.MaxOptimalPlans)
            {
                _tooMany = true;
                return;
            }

            _counts.Add([.. counts]);
        }

        public IEnumerable<MealPlan> ToPlans(MealProblem problem)
        {
            if (_tooMany)
            {
                throw SolverLimits.TooManyPlans();
            }

            _counts.Sort((a, b) => a.AsSpan().SequenceCompareTo(b));

            return _counts.Select(counts =>
                new MealPlan(problem.Recipes.Select((r, i) => KeyValuePair.Create(r.Name, counts[i]))));
        }
    }

    private sealed class Search
    {
        private readonly MealProblem _problem;
        private readonly long _target;
        private readonly CancellationToken _cancellationToken;
        private readonly StockTracker _stock;
        private readonly int[] _counts;

        public Search(MealProblem problem, long target, CancellationToken cancellationToken)
        {
            _problem = problem;
            _target = target;
            _cancellationToken = cancellationToken;
            _stock = new StockTracker(problem);
            _counts = new int[problem.Recipes.Length];
            Plans = new Closest(target);
        }

        public Closest Plans { get; }

        public long NodesVisited { get; private set; }

        public void Visit(int recipe, long peopleFed)
        {
            _cancellationToken.ThrowIfCancellationRequested();
            NodesVisited++;

            if (recipe == _counts.Length)
            {
                Plans.Offer(peopleFed, _counts);
                return;
            }

            // Even with every undecided recipe at its own maximum, the target is out of reach by
            // more than the best distance found.
            if (Plans.Distance != long.MaxValue && peopleFed + Reach(recipe) < _target - Plans.Distance)
            {
                return;
            }

            var feeds = _problem.Recipes[recipe].Feeds;
            var max = _stock.MaxCount(recipe);

            for (long count = 0; count <= max; count++)
            {
                var total = checked(peopleFed + count * feeds);

                // Larger counts only overshoot further.
                if (Plans.Distance != long.MaxValue && total - _target > Plans.Distance)
                {
                    break;
                }

                _counts[recipe] = (int)count;
                _stock.Take(recipe, (int)count);
                Visit(recipe + 1, total);
                _stock.Take(recipe, -(int)count);
            }
        }

        // What recipes from here on could feed if they did not compete for ingredients.
        private long Reach(int from)
        {
            long reach = 0;
            for (var recipe = from; recipe < _counts.Length; recipe++)
            {
                reach += (long)_stock.MaxCount(recipe) * _problem.Recipes[recipe].Feeds;
            }

            return reach;
        }
    }
}

/// <summary>The plan found for a number of people.</summary>
/// <param name="Target">The number of people asked for.</param>
/// <param name="MaxPeopleFed">The most the stock can feed.</param>
/// <param name="PeopleFed">People fed by the plans, which is the target if it can be met.</param>
/// <param name="Plans">The plans feeding that many, the recommended one first.</param>
/// <param name="Explanation">The recommended plan in plain language.</param>
/// <param name="SolveTime">How long the search took.</param>
/// <param name="NodesVisited">Search steps taken.</param>
public sealed record TargetOutcome(
    long Target,
    long MaxPeopleFed,
    long PeopleFed,
    ImmutableArray<PlanEvaluation> Plans,
    string Explanation,
    TimeSpan SolveTime,
    long NodesVisited)
{
    /// <summary>Whether the plans feed exactly the number asked for.</summary>
    public bool IsExactMatch => PeopleFed == Target;
}
