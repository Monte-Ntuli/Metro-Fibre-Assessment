using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Feasibility;
using RecipeOptimiser.Solvers;
using RecipeOptimiser.Solvers.Explanations;

namespace RecipeOptimiser.UnitTests;

public class PlanExplainerTests
{
    private static readonly Ingredient Flour = new("Flour");
    private static readonly Ingredient Egg = new("Egg");

    private static MealProblem CakeProblem(int flour, int eggs) => new(
        [new Recipe("Cake", 4, [new(Flour, 2), new(Egg, 1)])],
        new Pantry([new(Flour, flour), new(Egg, eggs)]));

    private static PlanExplanation Explain(MealProblem problem, int cakes, bool isOptimal = true)
    {
        var evaluation = PlanEvaluator.Evaluate(problem, new MealPlan([new("Cake", cakes)]));
        var gains = PlanExplainer.ExtraUnitGains(problem, new BranchAndBoundSolver());

        return PlanExplainer.Explain(problem, evaluation, isOptimal, gains);
    }

    [Fact]
    public void Says_what_to_cook_what_is_left_and_what_limits_the_result()
    {
        var explanation = Explain(CakeProblem(flour: 3, eggs: 5), cakes: 1);

        Assert.Equal(new DishSummary("Cake", 1, 4), Assert.Single(explanation.Dishes));
        Assert.Equal(Flour, Assert.Single(explanation.Limiting));
        Assert.Equal(
            """
            This plan feeds 4 people, the most possible with this stock.
            Cook:
            - 1 × Cake, feeding 4 people
            Left over: 1 Flour, 4 Egg.
            With one more Flour in stock, the best plan would feed 4 more.
            """.ReplaceLineEndings(),
            explanation.Text);
    }

    [Fact]
    public void Falls_back_to_used_up_ingredients_when_no_single_unit_helps()
    {
        // Another cake needs both more flour and another egg.
        var explanation = Explain(CakeProblem(flour: 2, eggs: 1), cakes: 1);

        Ingredient[] usedUp = [Flour, Egg];
        Assert.Equal(usedUp, explanation.Limiting);
        Assert.Contains("Nothing is left over.", explanation.Text);
        Assert.Contains("No single extra unit", explanation.Text);
    }

    [Fact]
    public void Does_not_claim_a_heuristic_plan_is_the_best() =>
        Assert.DoesNotContain("most possible", Explain(CakeProblem(4, 2), cakes: 1, isOptimal: false).Text);

    [Fact]
    public void Says_when_nothing_can_be_cooked()
    {
        var explanation = Explain(CakeProblem(flour: 1, eggs: 1), cakes: 0);

        Assert.Empty(explanation.Dishes);
        Assert.StartsWith("Nothing can be cooked", explanation.Text);
    }

    [Fact]
    public void Refuses_to_explain_a_plan_that_cannot_be_cooked() =>
        Assert.Throws<ArgumentException>(() => Explain(CakeProblem(flour: 1, eggs: 1), cakes: 1));

    [Fact]
    public void Refuses_to_value_extra_units_with_a_heuristic() =>
        Assert.Throws<ArgumentException>(
            () => PlanExplainer.ExtraUnitGains(CakeProblem(2, 1), new GreedyRatioSolver()));
}
