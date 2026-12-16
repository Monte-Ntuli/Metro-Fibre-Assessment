using FsCheck.Xunit;
using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Feasibility;
using RecipeOptimiser.Solvers;
using RecipeOptimiser.Solvers.TieBreaks;

namespace RecipeOptimiser.PropertyTests;

/// <summary>Properties of feeding a set number of people.</summary>
public class TargetProperties
{
    private static readonly ITieBreakRule Rule = new FewestLeftoversRule();

    [Property(Arbitrary = [typeof(Generators)])]
    public bool The_plan_found_is_as_close_to_the_target_as_any_plan_can_be(TargetCase c)
    {
        var outcome = TargetPeopleFinder.Find(c.Problem, c.Target, Rule);
        var bestDistance = FeasibleTotals(c.Problem).Min(total => Math.Abs(total - c.Target));

        return Math.Abs(outcome.PeopleFed - c.Target) == bestDistance;
    }

    [Property(Arbitrary = [typeof(Generators)])]
    public bool Every_plan_returned_can_be_cooked_and_feeds_the_number_reported(TargetCase c)
    {
        var outcome = TargetPeopleFinder.Find(c.Problem, c.Target, Rule);

        return outcome.Plans.Length > 0
            && outcome.Plans.All(p => p.IsFeasible && p.PeopleFed == outcome.PeopleFed);
    }

    [Property(Arbitrary = [typeof(Generators)])]
    public bool A_match_is_reported_exactly_when_the_target_can_be_fed(TargetCase c)
    {
        var outcome = TargetPeopleFinder.Find(c.Problem, c.Target, Rule);

        return outcome.IsExactMatch == FeasibleTotals(c.Problem).Contains(c.Target);
    }

    [Property(Arbitrary = [typeof(Generators)])]
    public bool Asking_for_more_than_is_possible_gives_the_maximum(TargetCase c)
    {
        var max = new ExhaustiveSolver().Solve(c.Problem).PeopleFed;
        var outcome = TargetPeopleFinder.Find(c.Problem, max + 1 + c.Target, Rule);

        return outcome.PeopleFed == max && outcome.MaxPeopleFed == max && !outcome.IsExactMatch;
    }

    [Property(Arbitrary = [typeof(Generators)])]
    public bool The_closest_total_is_the_lower_when_two_are_equally_near(TargetCase c)
    {
        var totals = FeasibleTotals(c.Problem);
        var outcome = TargetPeopleFinder.Find(c.Problem, c.Target, Rule);

        var nearest = totals.Min(t => Math.Abs(t - c.Target));
        var lowestNearest = totals.Where(t => Math.Abs(t - c.Target) == nearest).Min();

        return outcome.PeopleFed == lowestNearest;
    }

    // Every total some plan can reach, found by trying every plan.
    private static HashSet<long> FeasibleTotals(MealProblem problem)
    {
        var totals = new HashSet<long>();
        var counts = new int[problem.Recipes.Length];

        void Visit(int recipe)
        {
            if (recipe == counts.Length)
            {
                var plan = new MealPlan(problem.Recipes.Select((r, i) => KeyValuePair.Create(r.Name, counts[i])));
                var evaluation = PlanEvaluator.Evaluate(problem, plan);
                if (evaluation.IsFeasible)
                {
                    totals.Add(evaluation.PeopleFed);
                }

                return;
            }

            for (var count = 0; count <= Generators.MaxCount; count++)
            {
                counts[recipe] = count;
                Visit(recipe + 1);
            }
        }

        Visit(0);
        return totals;
    }
}
