using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Feasibility;
using RecipeOptimiser.Domain.Validation;

namespace RecipeOptimiser.UnitTests;

public class PlanEvaluatorTests
{
    private static readonly MealProblem Problem = SeedData.Load();

    private static MealPlan Plan(int burger, int pie, int sandwich, int pasta, int salad, int pizza) => new(
    [
        new("Burger", burger), new("Pie", pie), new("Sandwich", sandwich),
        new("Pasta", pasta), new("Salad", salad), new("Pizza", pizza),
    ]);

    private static Dictionary<string, long> ByName(
        IEnumerable<IngredientUsage> usage, Func<IngredientUsage, long> value) =>
        usage.ToDictionary(u => u.Ingredient.Name, value);

    [Theory]
    [InlineData(0, 0, 2, 1, 0, 2)]
    [InlineData(0, 2, 1, 1, 1, 1)]
    [InlineData(1, 1, 1, 1, 1, 1)]
    [InlineData(1, 2, 0, 1, 1, 1)]
    [InlineData(2, 0, 2, 0, 0, 2)]
    public void Reference_optimal_plans_are_feasible_and_feed_twelve(
        int burger, int pie, int sandwich, int pasta, int salad, int pizza)
    {
        var result = PlanEvaluator.Evaluate(Problem, Plan(burger, pie, sandwich, pasta, salad, pizza));

        Assert.True(result.IsFeasible);
        Assert.Empty(result.Shortages);
        Assert.Equal(12, result.PeopleFed);
    }

    [Fact]
    public void Used_and_leftover_amounts_are_reported_for_every_ingredient()
    {
        var result = PlanEvaluator.Evaluate(Problem, Plan(0, 0, 2, 1, 0, 2));

        Assert.Equal(
            new Dictionary<string, long>
            {
                ["Cucumber"] = 2, ["Olives"] = 2, ["Lettuce"] = 0, ["Meat"] = 1,
                ["Tomato"] = 5, ["Cheese"] = 8, ["Dough"] = 10,
            },
            ByName(result.Ingredients, u => u.Used));
        Assert.Equal(
            new Dictionary<string, long>
            {
                ["Cucumber"] = 0, ["Olives"] = 0, ["Lettuce"] = 3, ["Meat"] = 5,
                ["Tomato"] = 1, ["Cheese"] = 0, ["Dough"] = 0,
            },
            ByName(result.Ingredients, u => u.Leftover));
    }

    [Fact]
    public void Infeasible_plan_lists_each_shortage_and_its_size()
    {
        var result = PlanEvaluator.Evaluate(Problem, Plan(0, 0, 0, 0, 0, 3));

        Assert.False(result.IsFeasible);
        Assert.Equal(
            new Dictionary<string, long> { ["Olives"] = 1, ["Cheese"] = 1 },
            ByName(result.Shortages, u => u.Shortfall));
        Assert.All(result.Shortages, u => Assert.Equal(0, u.Leftover));
    }

    [Fact]
    public void Empty_plan_uses_nothing_and_feeds_nobody()
    {
        var result = PlanEvaluator.Evaluate(Problem, MealPlan.Empty);

        Assert.True(result.IsFeasible);
        Assert.Equal(0, result.PeopleFed);
        Assert.All(result.Ingredients, u => Assert.Equal(u.Available, u.Leftover));
    }

    [Fact]
    public void Recipe_names_match_regardless_of_case() =>
        Assert.Equal(4, PlanEvaluator.Evaluate(Problem, new MealPlan([new("PIZZA", 1)])).PeopleFed);

    [Fact]
    public void Unknown_recipes_are_rejected()
    {
        var plan = new MealPlan([new("Soup", 1), new("Pie", 1), new("Curry", 2)]);

        var exception = Assert.Throws<DomainValidationException>(() => PlanEvaluator.Evaluate(Problem, plan));

        Assert.Equal(["counts.Curry", "counts.Soup"], exception.Errors.Select(e => e.Field));
    }

    [Fact]
    public void Large_counts_do_not_wrap_around()
    {
        var result = PlanEvaluator.Evaluate(Problem, new MealPlan([new("Pizza", int.MaxValue)]));

        Assert.False(result.IsFeasible);
        Assert.Equal(4L * int.MaxValue, result.PeopleFed);
    }

    [Fact]
    public void Totals_too_large_to_add_up_are_rejected()
    {
        var flour = new Ingredient("Flour");
        var problem = new MealProblem(
            new[] { "A", "B", "C" }.Select(n => new Recipe(n, int.MaxValue, [new(flour, 1)])),
            new Pantry([new(flour, 1)]));
        var plan = new MealPlan([new("A", int.MaxValue), new("B", int.MaxValue), new("C", int.MaxValue)]);

        Assert.Throws<DomainValidationException>(() => PlanEvaluator.Evaluate(problem, plan));
    }
}
