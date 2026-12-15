using System.Collections.Immutable;
using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Feasibility;

namespace RecipeOptimiser.Solvers;

/// <summary>What a solver found.</summary>
public sealed class SolverResult
{
    private SolverResult(long peopleFed, ImmutableArray<MealPlan> plans, long nodesVisited)
    {
        PeopleFed = peopleFed;
        Plans = plans;
        NodesVisited = nodesVisited;
    }

    /// <summary>People fed by each of the plans. The maximum possible if the solver is exact.</summary>
    public long PeopleFed { get; }

    /// <summary>
    /// The plans feeding that many people. A solver that finds every tie returns them all.
    /// </summary>
    public ImmutableArray<MealPlan> Plans { get; }

    /// <summary>Search steps taken, for comparing how much work solvers do.</summary>
    public long NodesVisited { get; }

    /// <summary>
    /// Builds a result, checking every plan against <see cref="PlanEvaluator"/> so that a faulty
    /// solver fails loudly instead of returning a wrong answer.
    /// </summary>
    /// <param name="problem">The problem that was solved.</param>
    /// <param name="peopleFed">People fed by each plan.</param>
    /// <param name="plans">The plans found.</param>
    /// <param name="nodesVisited">Search steps taken.</param>
    /// <exception cref="InvalidOperationException">A plan is infeasible or feeds a different number.</exception>
    public static SolverResult Create(
        MealProblem problem, long peopleFed, IEnumerable<MealPlan> plans, long nodesVisited)
    {
        ImmutableArray<MealPlan> found = [.. plans];

        foreach (var plan in found)
        {
            var evaluation = PlanEvaluator.Evaluate(problem, plan);

            if (!evaluation.IsFeasible || evaluation.PeopleFed != peopleFed)
            {
                throw new InvalidOperationException("The solver returned a plan that does not check out.");
            }
        }

        return new SolverResult(peopleFed, found, nodesVisited);
    }
}
