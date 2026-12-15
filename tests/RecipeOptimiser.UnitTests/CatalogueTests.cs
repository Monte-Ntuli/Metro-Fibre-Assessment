using RecipeOptimiser.Solvers;
using RecipeOptimiser.Solvers.TieBreaks;

namespace RecipeOptimiser.UnitTests;

public class CatalogueTests
{
    [Fact]
    public void Every_solver_in_the_assembly_is_offered()
    {
        var implemented = typeof(IMealPlanSolver).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.IsAssignableTo(typeof(IMealPlanSolver)));

        Assert.Equal(
            implemented.Select(t => t.Name).Order().ToArray(),
            SolverCatalog.All.Select(s => s.GetType().Name).Order().ToArray());
    }

    [Fact]
    public void Defaults_exist()
    {
        Assert.NotNull(SolverCatalog.Find(SolverCatalog.DefaultName));
        Assert.NotNull(TieBreakRules.Find(TieBreakRules.DefaultName));
    }

    [Fact]
    public void Optimising_recommends_the_plan_the_tie_break_prefers()
    {
        var outcome = MealPlanOptimiser.Optimise(
            SeedData.Load(), SolverCatalog.Find("Branch-And-Bound")!, TieBreakRules.Find("most-variety")!);

        Assert.True(outcome.IsOptimal);
        Assert.Equal(5, outcome.Plans.Length);
        Assert.Equal(6, outcome.Plans[0].Plan.Counts.Count);
        Assert.NotEmpty(outcome.Explanation.ExtraUnitGains);
    }
}
