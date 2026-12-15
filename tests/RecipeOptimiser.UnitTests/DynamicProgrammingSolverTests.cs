using RecipeOptimiser.Domain;
using RecipeOptimiser.Solvers;

namespace RecipeOptimiser.UnitTests;

public class DynamicProgrammingSolverTests
{
    [Fact]
    public void Lists_the_same_plans_in_the_same_order_as_the_exhaustive_solver() =>
        Assert.Equal(
            new ExhaustiveSolver().Solve(SeedData.Load()).Plans.ToArray(),
            new DynamicProgrammingSolver().Solve(SeedData.Load()).Plans.ToArray());

    [Fact]
    public void Gives_up_clearly_when_there_are_too_many_states() =>
        Assert.Throws<SolverLimitExceededException>(
            () => new DynamicProgrammingSolver(maxStates: 10).Solve(SeedData.Load()));

    [Fact]
    public void Gives_up_clearly_when_stock_vectors_cannot_be_numbered()
    {
        Ingredient[] ingredients = [.. Enumerable.Range(0, 5).Select(i => new Ingredient($"I{i}"))];
        var problem = new MealProblem(
            [new Recipe("Feast", 1, ingredients.Select(i => new IngredientQuantity(i, 1)))],
            new Pantry(ingredients.Select(i => new IngredientQuantity(i, int.MaxValue))));

        Assert.Throws<SolverLimitExceededException>(() => new DynamicProgrammingSolver().Solve(problem));
    }

    [Fact]
    public void Makes_a_single_recipe_as_often_as_possible_without_stepping_through_each_count()
    {
        var flour = new Ingredient("Flour");
        var problem = new MealProblem(
            [new Recipe("Bread", 2, [new(flour, 1)])], new Pantry([new(flour, 1_000_000)]));

        var result = new DynamicProgrammingSolver(maxStates: 1).Solve(problem);

        Assert.Equal(2_000_000, result.PeopleFed);
    }
}
