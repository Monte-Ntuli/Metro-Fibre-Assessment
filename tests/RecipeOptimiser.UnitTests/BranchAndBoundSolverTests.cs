using RecipeOptimiser.Domain;
using RecipeOptimiser.Solvers;

namespace RecipeOptimiser.UnitTests;

public class BranchAndBoundSolverTests
{
    [Fact]
    public void Lists_the_same_plans_in_the_same_order_as_the_exhaustive_solver() =>
        Assert.Equal(
            new ExhaustiveSolver().Solve(SeedData.Load()).Plans.ToArray(),
            new BranchAndBoundSolver().Solve(SeedData.Load()).Plans.ToArray());

    [Fact]
    public void Visits_fewer_nodes_than_the_exhaustive_solver()
    {
        var exhaustive = new ExhaustiveSolver().Solve(SeedData.Load());
        var pruned = new BranchAndBoundSolver().Solve(SeedData.Load());

        Assert.True(
            pruned.NodesVisited < exhaustive.NodesVisited,
            $"{pruned.NodesVisited} is not fewer than {exhaustive.NodesVisited}.");
    }

    [Fact]
    public void Does_not_prune_a_recipe_that_needs_none_of_the_missing_ingredient()
    {
        var lettuce = new Ingredient("Lettuce");
        var dough = new Ingredient("Dough");
        var problem = new MealProblem(
            [new Recipe("Salad", 3, [new(lettuce, 2)]), new Recipe("Pie", 1, [new(dough, 2)])],
            new Pantry([new(lettuce, 0), new(dough, 4)]));

        Assert.Equal(2, new BranchAndBoundSolver().Solve(problem).PeopleFed);
    }
}
