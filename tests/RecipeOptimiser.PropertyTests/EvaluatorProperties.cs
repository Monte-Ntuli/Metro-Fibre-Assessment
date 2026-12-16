using FsCheck.Xunit;
using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Feasibility;

namespace RecipeOptimiser.PropertyTests;

/// <summary>Properties of checking a plan, which every solver relies on.</summary>
public class EvaluatorProperties
{
    [Property(Arbitrary = [typeof(Generators)])]
    public bool Feasible_means_no_ingredient_is_short(PlanCase c)
    {
        var evaluation = PlanEvaluator.Evaluate(c.Problem, c.Plan);

        return evaluation.IsFeasible == evaluation.Ingredients.All(i => i.Shortfall == 0);
    }

    [Property(Arbitrary = [typeof(Generators)])]
    public bool What_is_used_is_what_the_dishes_need(PlanCase c)
    {
        var evaluation = PlanEvaluator.Evaluate(c.Problem, c.Plan);

        return evaluation.Ingredients.All(usage =>
            usage.Used == c.Problem.Recipes.Sum(r =>
                (long)c.Plan.CountOf(r.Name) * r.Ingredients.Where(i => i.Ingredient == usage.Ingredient).Sum(i => i.Quantity)));
    }

    [Property(Arbitrary = [typeof(Generators)])]
    public bool Stock_is_either_left_over_or_short_never_both(PlanCase c) =>
        PlanEvaluator.Evaluate(c.Problem, c.Plan).Ingredients.All(i =>
            i.Leftover >= 0 && i.Shortfall >= 0 && (i.Leftover == 0 || i.Shortfall == 0)
            && i.Available - i.Used == i.Leftover - i.Shortfall);

    [Property(Arbitrary = [typeof(Generators)])]
    public bool People_fed_is_feeds_times_count_added_up(PlanCase c) =>
        PlanEvaluator.Evaluate(c.Problem, c.Plan).PeopleFed ==
            c.Problem.Recipes.Sum(r => (long)r.Feeds * c.Plan.CountOf(r.Name));

    [Property(Arbitrary = [typeof(Generators)])]
    public bool Cooking_nothing_is_always_possible_and_feeds_nobody(MealProblem problem)
    {
        var evaluation = PlanEvaluator.Evaluate(problem, MealPlan.Empty);

        return evaluation.IsFeasible && evaluation.PeopleFed == 0
            && evaluation.Ingredients.All(i => i.Leftover == i.Available);
    }

    [Property(Arbitrary = [typeof(Generators)])]
    public bool A_plan_that_can_be_cooked_stays_possible_when_a_dish_is_removed(PlanCase c)
    {
        var evaluation = PlanEvaluator.Evaluate(c.Problem, c.Plan);
        if (!evaluation.IsFeasible || c.Problem.Recipes.IsEmpty)
        {
            return true;
        }

        var smaller = new MealPlan(c.Problem.Recipes.Select((r, i) =>
            KeyValuePair.Create(r.Name, i == 0 ? 0 : c.Plan.CountOf(r.Name))));

        return PlanEvaluator.Evaluate(c.Problem, smaller).IsFeasible;
    }
}
