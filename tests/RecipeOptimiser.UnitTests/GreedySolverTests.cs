using RecipeOptimiser.Domain;
using RecipeOptimiser.Solvers;

namespace RecipeOptimiser.UnitTests;

public class GreedySolverTests
{
    private static MealPlan Plan(int burger, int pie, int sandwich, int pasta, int salad, int pizza) => new(
    [
        new("Burger", burger), new("Pie", pie), new("Sandwich", sandwich),
        new("Pasta", pasta), new("Salad", salad), new("Pizza", pizza),
    ]);

    [Fact]
    public void Biggest_dish_first_stops_one_short_of_the_maximum()
    {
        var result = new GreedyBiggestDishSolver().Solve(SeedData.Load());

        Assert.Equal(11, result.PeopleFed);
        Assert.Equal(Plan(0, 1, 0, 1, 0, 2), Assert.Single(result.Plans));
    }

    [Fact]
    public void Best_ratio_first_happens_to_reach_the_maximum_on_the_reference_data()
    {
        var result = new GreedyRatioSolver().Solve(SeedData.Load());

        Assert.Equal(12, result.PeopleFed);
        Assert.Equal(Plan(0, 0, 2, 1, 0, 2), Assert.Single(result.Plans));
    }

    [Theory]
    [InlineData("greedy-biggest-dish")]
    [InlineData("greedy-ratio")]
    public void Either_rule_can_miss_the_maximum(string name)
    {
        // The large dish scores higher on both rules, but two small ones feed more.
        var flour = new Ingredient("Flour");
        var problem = new MealProblem(
            [new Recipe("Large", 7, [new(flour, 6)]), new Recipe("Small", 5, [new(flour, 5)])],
            new Pantry([new(flour, 10)]));
        GreedySolver solver = name == "greedy-ratio" ? new GreedyRatioSolver() : new GreedyBiggestDishSolver();

        Assert.Equal(7, solver.Solve(problem).PeopleFed);
        Assert.Equal(10, new ExhaustiveSolver().Solve(problem).PeopleFed);
    }

    [Fact]
    public void Equal_scores_are_taken_in_the_order_listed()
    {
        var flour = new Ingredient("Flour");
        var problem = new MealProblem(
            [new Recipe("First", 2, [new(flour, 2)]), new Recipe("Second", 2, [new(flour, 2)])],
            new Pantry([new(flour, 2)]));

        Assert.Equal(
            new MealPlan([new("First", 1)]),
            Assert.Single(new GreedyBiggestDishSolver().Solve(problem).Plans));
    }
}
