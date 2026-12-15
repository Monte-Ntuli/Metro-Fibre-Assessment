using RecipeOptimiser.Domain;

namespace RecipeOptimiser.Solvers;

/// <summary>The best total a search has found, and the counts of every plan that reaches it.</summary>
internal sealed class BestPlans
{
    private readonly List<int[]> _counts = [];
    private bool _tooMany;

    public long Best { get; private set; }

    public void Offer(long peopleFed, int[] counts)
    {
        if (peopleFed < Best)
        {
            return;
        }

        if (peopleFed > Best)
        {
            Best = peopleFed;
            _counts.Clear();
            _tooMany = false;
        }

        // Only give up at the end: a better total may yet be found, with few plans.
        if (_counts.Count == SolverLimits.MaxOptimalPlans)
        {
            _tooMany = true;
            return;
        }

        _counts.Add([.. counts]);
    }

    /// <summary>The plans in order of recipe counts, so that every solver lists them alike.</summary>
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
