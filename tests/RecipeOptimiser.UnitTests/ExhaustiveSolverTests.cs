using RecipeOptimiser.Domain;
using RecipeOptimiser.Solvers;

namespace RecipeOptimiser.UnitTests;

public class ExhaustiveSolverTests
{
    private static MealPlan Plan(int burger, int pie, int sandwich, int pasta, int salad, int pizza) => new(
    [
        new("Burger", burger), new("Pie", pie), new("Sandwich", sandwich),
        new("Pasta", pasta), new("Salad", salad), new("Pizza", pizza),
    ]);

    [Fact]
    public void Finds_exactly_the_five_reference_plans()
    {
        var result = new ExhaustiveSolver().Solve(SeedData.Load());

        // Typed, so that the plans are compared one by one and in order.
        MealPlan[] expected =
        [
            Plan(0, 0, 2, 1, 0, 2),
            Plan(0, 2, 1, 1, 1, 1),
            Plan(1, 1, 1, 1, 1, 1),
            Plan(1, 2, 0, 1, 1, 1),
            Plan(2, 0, 2, 0, 0, 2),
        ];

        // The solver lists plans in order of recipe counts, so the output is the same on every run.
        Assert.Equal(expected, result.Plans);
    }

    [Fact]
    public void Result_that_does_not_check_out_is_refused() =>
        Assert.Throws<InvalidOperationException>(
            () => SolverResult.Create(SeedData.Load(), 12, [Plan(0, 0, 0, 0, 0, 3)], 0));
}
