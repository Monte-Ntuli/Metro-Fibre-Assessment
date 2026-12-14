using RecipeOptimiser.Domain;
using RecipeOptimiser.Solvers;
using RecipeOptimiser.Solvers.TieBreaks;

namespace RecipeOptimiser.UnitTests;

public class TieBreakTests
{
    private static readonly MealProblem Problem = SeedData.Load();

    private static MealPlan Plan(int burger, int pie, int sandwich, int pasta, int salad, int pizza) => new(
    [
        new("Burger", burger), new("Pie", pie), new("Sandwich", sandwich),
        new("Pasta", pasta), new("Salad", salad), new("Pizza", pizza),
    ]);

    private static MealPlan Preferred(ITieBreakRule rule, IMealPlanSolver? solver = null) =>
        TieBreaker.Rank(Problem, (solver ?? new ExhaustiveSolver()).Solve(Problem), rule)[0].Plan;

    [Fact]
    public void Fewest_leftovers_picks_the_plan_leaving_one_unit() =>
        Assert.Equal(Plan(1, 2, 0, 1, 1, 1), Preferred(new FewestLeftoversRule()));

    [Fact]
    public void Most_variety_picks_the_plan_using_every_recipe() =>
        Assert.Equal(Plan(1, 1, 1, 1, 1, 1), Preferred(new MostVarietyRule()));

    [Fact]
    public void Fewest_dishes_picks_the_plan_with_five_dishes() =>
        Assert.Equal(Plan(0, 0, 2, 1, 0, 2), Preferred(new FewestDishesRule()));

    [Fact]
    public void Later_rules_in_a_chain_decide_what_earlier_ones_leave_level()
    {
        // Only one plan has five dishes, but all six recipes appear in only one too.
        Assert.Equal(
            Plan(0, 0, 2, 1, 0, 2),
            Preferred(new TieBreakChain(new FewestDishesRule(), new MostVarietyRule())));
        Assert.Equal(
            Plan(1, 1, 1, 1, 1, 1),
            Preferred(new TieBreakChain(new MostVarietyRule(), new FewestDishesRule())));
    }

    [Fact]
    public void Choice_does_not_depend_on_which_exact_solver_ran()
    {
        ITieBreakRule rule = new MostVarietyRule();
        var expected = Preferred(rule);

        Assert.Equal(expected, Preferred(rule, new BranchAndBoundSolver()));
        Assert.Equal(expected, Preferred(rule, new DynamicProgrammingSolver()));
    }

    [Fact]
    public void Ranking_keeps_every_plan() =>
        Assert.Equal(5, TieBreaker.Rank(Problem, new ExhaustiveSolver().Solve(Problem), new FewestDishesRule()).Length);
}
