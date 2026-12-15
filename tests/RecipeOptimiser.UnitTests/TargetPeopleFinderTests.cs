using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Feasibility;
using RecipeOptimiser.Solvers;
using RecipeOptimiser.Solvers.TieBreaks;

namespace RecipeOptimiser.UnitTests;

public class TargetPeopleFinderTests
{
    private static readonly ITieBreakRule Rule = new FewestLeftoversRule();

    [Theory]
    [InlineData(12)]
    [InlineData(7)]
    [InlineData(1)]
    [InlineData(0)]
    public void Feeds_exactly_the_requested_number_when_the_reference_stock_allows(int target)
    {
        var outcome = TargetPeopleFinder.Find(SeedData.Load(), target, Rule);

        Assert.True(outcome.IsExactMatch);
        Assert.Equal(target, outcome.PeopleFed);
        Assert.Equal(12, outcome.MaxPeopleFed);
        Assert.All(outcome.Plans, p => Assert.True(p.IsFeasible && p.PeopleFed == target));
    }

    [Fact]
    public void Lists_all_five_best_plans_for_the_maximum()
    {
        var outcome = TargetPeopleFinder.Find(SeedData.Load(), 12, Rule);

        Assert.Equal(5, outcome.Plans.Length);
    }

    [Fact]
    public void Says_so_and_gives_the_best_it_can_when_the_target_is_too_high()
    {
        var outcome = TargetPeopleFinder.Find(SeedData.Load(), 40, Rule);

        Assert.False(outcome.IsExactMatch);
        Assert.Equal(12, outcome.PeopleFed);
        Assert.Contains("cannot feed 40 people", outcome.Explanation);
        Assert.Contains("12 people", outcome.Explanation);
    }

    [Fact]
    public void Prefers_the_lower_total_when_two_are_equally_close()
    {
        // Only 2 or 4 can be fed, and 3 is exactly between them.
        var flour = new Ingredient("Flour");
        var problem = new MealProblem(
            [new Recipe("Loaf", 2, [new(flour, 1)])],
            new Pantry([new(flour, 2)]));

        var outcome = TargetPeopleFinder.Find(problem, 3, Rule);

        Assert.False(outcome.IsExactMatch);
        Assert.Equal(2, outcome.PeopleFed);
        Assert.Contains("No plan feeds exactly 3 people", outcome.Explanation);
    }

    [Fact]
    public void Applies_the_tie_break_rule_to_plans_feeding_the_same_number()
    {
        var problem = SeedData.Load();

        var fewestDishes = TargetPeopleFinder.Find(problem, 12, new FewestDishesRule()).Plans[0].Plan;
        var mostVariety = TargetPeopleFinder.Find(problem, 12, new MostVarietyRule()).Plans[0].Plan;

        Assert.NotEqual(fewestDishes, mostVariety);
    }

    [Fact]
    public void Rejects_a_negative_target() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => TargetPeopleFinder.Find(SeedData.Load(), -1, Rule));

    [Fact]
    public void Stops_when_cancelled() =>
        Assert.ThrowsAny<OperationCanceledException>(
            () => TargetPeopleFinder.Find(SeedData.Load(), 5, Rule, new CancellationToken(canceled: true)));

    [Fact]
    public void Gives_up_when_too_many_plans_tie()
    {
        var flour = new Ingredient("Flour");
        var problem = new MealProblem(
            [new Recipe("A", 1, [new(flour, 1)]), new Recipe("B", 1, [new(flour, 1)])],
            new Pantry([new(flour, SolverLimits.MaxOptimalPlans)]));

        Assert.Throws<SolverLimitExceededException>(
            () => TargetPeopleFinder.Find(problem, SolverLimits.MaxOptimalPlans - 1, Rule));
    }

    [Fact]
    public void Matches_a_brute_force_answer_on_random_problems()
    {
        // A fixed seed, so that a failure can be reproduced.
        var random = new Random(20261215);

        for (var run = 0; run < 400; run++)
        {
            var problem = RandomProblem(random);
            var feasible = EveryFeasiblePlan(problem);
            var maximum = feasible.Max(p => p.PeopleFed);
            var target = random.Next(0, (int)maximum + 4);

            var expected = feasible
                .GroupBy(p => p.PeopleFed)
                .OrderBy(g => Math.Abs(g.Key - target)).ThenBy(g => g.Key)
                .First();

            var outcome = TargetPeopleFinder.Find(problem, target, Rule);

            Assert.True(expected.Key == outcome.PeopleFed, $"Run {run}: wrong total for target {target}.");
            Assert.True(
                expected.Select(p => p.Plan).ToHashSet().SetEquals(outcome.Plans.Select(p => p.Plan)),
                $"Run {run}: different plans for target {target}.");
            Assert.Equal(maximum, outcome.MaxPeopleFed);
        }
    }

    // Every way to cook, found without any of the finder's cuts.
    private static List<PlanEvaluation> EveryFeasiblePlan(MealProblem problem)
    {
        var found = new List<PlanEvaluation>();
        var counts = new int[problem.Recipes.Length];

        void Visit(int recipe)
        {
            if (recipe == counts.Length)
            {
                var plan = new MealPlan(problem.Recipes.Select((r, i) => KeyValuePair.Create(r.Name, counts[i])));
                var evaluation = PlanEvaluator.Evaluate(problem, plan);
                if (evaluation.IsFeasible)
                {
                    found.Add(evaluation);
                }

                return;
            }

            for (var count = 0; count <= 12; count++)
            {
                counts[recipe] = count;
                Visit(recipe + 1);
            }
        }

        Visit(0);
        return found;
    }

    private static MealProblem RandomProblem(Random random)
    {
        Ingredient[] ingredients = [.. Enumerable.Range(0, random.Next(1, 4)).Select(i => new Ingredient($"I{i}"))];

        var recipes = Enumerable.Range(0, random.Next(1, 4)).Select(r => new Recipe(
            $"R{r}",
            random.Next(1, 6),
            ingredients
                .OrderBy(_ => random.Next())
                .Take(random.Next(1, ingredients.Length + 1))
                .Select(i => new IngredientQuantity(i, random.Next(1, 4)))
                .ToArray()))
            .ToArray();

        // At most 8 units of anything, so no recipe can be made more than 12 times.
        return new MealProblem(recipes, new Pantry(ingredients.Select(i => new IngredientQuantity(i, random.Next(0, 9)))));
    }
}
