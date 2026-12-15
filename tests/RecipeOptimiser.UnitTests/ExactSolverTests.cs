using RecipeOptimiser.Domain;
using RecipeOptimiser.Solvers;

namespace RecipeOptimiser.UnitTests;

/// <summary>Rules every exact solver must meet. New solvers are picked up automatically.</summary>
public class ExactSolverTests
{
    public static TheoryData<string> Solvers => [.. All.Keys];

    private static readonly Dictionary<string, IMealPlanSolver> All = typeof(IMealPlanSolver).Assembly
        .GetTypes()
        .Where(t => t is { IsClass: true, IsAbstract: false } && t.IsAssignableTo(typeof(IMealPlanSolver)))
        .Select(t => (IMealPlanSolver)Activator.CreateInstance(t)!)
        .Where(s => s.IsExact)
        .ToDictionary(s => s.Name);

    private static readonly Ingredient Flour = new("Flour");

    private static MealProblem FlourProblem(int stock, params (string Name, int Feeds, int Uses)[] recipes) => new(
        recipes.Select(r => new Recipe(r.Name, r.Feeds, [new(Flour, r.Uses)])),
        new Pantry([new(Flour, stock)]));

    [Theory]
    [MemberData(nameof(Solvers))]
    public void Feeds_twelve_from_the_reference_data(string solver)
    {
        var result = All[solver].Solve(SeedData.Load());

        Assert.Equal(12, result.PeopleFed);
        Assert.NotEmpty(result.Plans);
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public void Cooks_nothing_when_no_recipe_can_be_made(string solver)
    {
        var result = All[solver].Solve(FlourProblem(1, ("Cake", 5, 2)));

        Assert.Equal(0, result.PeopleFed);
        Assert.Equal(MealPlan.Empty, Assert.Single(result.Plans));
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public void Handles_a_problem_with_no_recipes(string solver) =>
        Assert.Equal(0, All[solver].Solve(FlourProblem(5)).PeopleFed);

    [Theory]
    [MemberData(nameof(Solvers))]
    public void Stops_when_cancelled(string solver) =>
        Assert.ThrowsAny<OperationCanceledException>(
            () => All[solver].Solve(SeedData.Load(), new CancellationToken(canceled: true)));

    [Theory]
    [MemberData(nameof(Solvers))]
    public void Agrees_with_the_exhaustive_solver_on_random_problems(string solver)
    {
        // A fixed seed, so that a failure can be reproduced.
        var random = new Random(20261214);
        var baseline = new ExhaustiveSolver();

        for (var run = 0; run < 500; run++)
        {
            var problem = RandomProblem(random);
            var expected = baseline.Solve(problem);

            var actual = All[solver].Solve(problem);

            Assert.True(expected.PeopleFed == actual.PeopleFed, $"Run {run}: wrong maximum.");
            Assert.True(
                expected.Plans.Length == actual.Plans.Length && expected.Plans.ToHashSet().SetEquals(actual.Plans),
                $"Run {run}: different optimal plans.");
        }
    }

    [Theory]
    [MemberData(nameof(Solvers))]
    public void Gives_up_when_too_many_plans_tie(string solver) =>
        Assert.Throws<SolverLimitExceededException>(
            () => All[solver].Solve(FlourProblem(SolverLimits.MaxOptimalPlans, ("A", 1, 1), ("B", 1, 1))));

    [Theory]
    [MemberData(nameof(Solvers))]
    public void Lists_every_plan_up_to_the_limit(string solver) =>
        Assert.Equal(
            SolverLimits.MaxOptimalPlans,
            All[solver].Solve(FlourProblem(SolverLimits.MaxOptimalPlans - 1, ("A", 1, 1), ("B", 1, 1))).Plans.Length);

    private static MealProblem RandomProblem(Random random)
    {
        Ingredient[] ingredients = [.. Enumerable.Range(0, random.Next(1, 5)).Select(i => new Ingredient($"I{i}"))];

        var recipes = Enumerable.Range(0, random.Next(1, 6)).Select(r => new Recipe(
            $"R{r}",
            random.Next(1, 7),
            ingredients
                .OrderBy(_ => random.Next())
                .Take(random.Next(1, ingredients.Length + 1))
                .Select(i => new IngredientQuantity(i, random.Next(1, 4)))
                .ToArray()))
            .ToArray();

        // Zero stock included, so that some ingredients rule recipes out.
        return new MealProblem(recipes, new Pantry(ingredients.Select(i => new IngredientQuantity(i, random.Next(0, 9)))));
    }
}
