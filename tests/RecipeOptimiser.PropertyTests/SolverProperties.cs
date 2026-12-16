using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Feasibility;
using RecipeOptimiser.Solvers;
using RecipeOptimiser.Solvers.Explanations;
using RecipeOptimiser.Solvers.TieBreaks;

namespace RecipeOptimiser.PropertyTests;

/// <summary>
/// Things that must hold for every problem, not only the reference data. FsCheck tries hundreds of
/// random problems per property and, when one fails, shrinks it and prints the seed to replay it.
/// </summary>
public class SolverProperties
{
    private static readonly IMealPlanSolver Baseline = new ExhaustiveSolver();

    private static IEnumerable<IMealPlanSolver> Exact => SolverCatalog.All.Where(s => s.IsExact);

    [Property(Arbitrary = [typeof(Generators)])]
    public bool Every_solver_returns_only_plans_that_can_be_cooked_and_feed_what_it_claims(MealProblem problem) =>
        SolverCatalog.All.All(solver =>
        {
            var result = solver.Solve(problem);

            return result.Plans.All(plan =>
            {
                var evaluation = PlanEvaluator.Evaluate(problem, plan);
                return evaluation.IsFeasible && evaluation.PeopleFed == result.PeopleFed;
            });
        });

    [Property(Arbitrary = [typeof(Generators)])]
    public bool Exact_solvers_agree_on_the_maximum_and_on_every_optimal_plan(MealProblem problem)
    {
        var expected = Baseline.Solve(problem);

        return Exact.All(solver =>
        {
            var actual = solver.Solve(problem);
            return actual.PeopleFed == expected.PeopleFed
                && actual.Plans.ToHashSet().SetEquals(expected.Plans);
        });
    }

    [Property(Arbitrary = [typeof(Generators)])]
    public bool No_solver_beats_the_optimum(MealProblem problem)
    {
        var best = Baseline.Solve(problem).PeopleFed;
        return SolverCatalog.All.All(solver => solver.Solve(problem).PeopleFed <= best);
    }

    [Property(Arbitrary = [typeof(Generators)])]
    public bool More_stock_never_feeds_fewer_people(MealProblem problem, PositiveInt which)
    {
        var stock = problem.Pantry.Stock;
        var index = which.Get % stock.Length;
        var richer = new MealProblem(
            problem.Recipes,
            new Pantry(stock.SetItem(index, stock[index] with { Quantity = stock[index].Quantity + 1 })));

        return Baseline.Solve(richer).PeopleFed >= Baseline.Solve(problem).PeopleFed;
    }

    [Property(Arbitrary = [typeof(Generators)])]
    public bool Dropping_a_recipe_never_feeds_more_people(MealProblem problem)
    {
        if (problem.Recipes.IsEmpty)
        {
            return true;
        }

        var fewer = new MealProblem(problem.Recipes.RemoveAt(0), problem.Pantry);

        return Baseline.Solve(fewer).PeopleFed <= Baseline.Solve(problem).PeopleFed;
    }

    [Property(Arbitrary = [typeof(Generators)])]
    public bool The_order_of_the_recipes_does_not_change_the_answer(MealProblem problem)
    {
        var reversed = new MealProblem(problem.Recipes.Reverse(), problem.Pantry);

        var a = Baseline.Solve(problem);
        var b = Baseline.Solve(reversed);

        return a.PeopleFed == b.PeopleFed && a.Plans.ToHashSet().SetEquals(b.Plans);
    }

    [Property(Arbitrary = [typeof(Generators)])]
    public bool Every_tie_break_picks_an_optimal_plan_that_no_other_optimal_plan_beats(MealProblem problem) =>
        TieBreakRules.All.All(rule =>
        {
            var result = Baseline.Solve(problem);
            var ranked = TieBreaker.Rank(problem, result, rule);

            return ranked.Length == result.Plans.Length
                && ranked.All(p => p.IsFeasible && p.PeopleFed == result.PeopleFed)
                && ranked.All(other => rule.Compare(ranked[0], other) <= 0);
        });

    [Property(Arbitrary = [typeof(Generators)])]
    public bool The_recommendation_does_not_depend_on_which_exact_solver_found_the_plans(MealProblem problem) =>
        TieBreakRules.All.All(rule =>
        {
            var chosen = Exact
                .Select(solver => TieBreaker.Rank(problem, solver.Solve(problem), rule)[0].Plan)
                .Distinct();

            return chosen.Count() == 1;
        });

    [Property(Arbitrary = [typeof(Generators)])]
    public bool Extra_unit_gains_are_never_negative_and_match_a_fresh_solve(MealProblem problem)
    {
        var best = Baseline.Solve(problem).PeopleFed;
        var gains = PlanExplainer.ExtraUnitGains(problem, Baseline);
        var stock = problem.Pantry.Stock;

        return gains.Length == stock.Length
            && gains.Select((gain, i) =>
            {
                var richer = new MealProblem(
                    problem.Recipes,
                    new Pantry(stock.SetItem(i, stock[i] with { Quantity = stock[i].Quantity + 1 })));
                return gain.ExtraPeopleFed >= 0 && gain.ExtraPeopleFed == Baseline.Solve(richer).PeopleFed - best;
            }).All(ok => ok);
    }
}
