using RecipeOptimiser.Api.Contracts;
using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Feasibility;
using RecipeOptimiser.Solvers;
using RecipeOptimiser.Solvers.TieBreaks;

namespace RecipeOptimiser.Api.Mapping;

internal static class ResponseMapping
{
    public static RecipeDto ToDto(this Recipe recipe) => new(
        recipe.Name,
        recipe.Feeds,
        recipe.Ingredients.ToDictionary(i => i.Ingredient.Name, i => i.Quantity));

    public static PantryResponse ToResponse(this Pantry pantry) =>
        new(pantry.Stock.ToDictionary(s => s.Ingredient.Name, s => s.Quantity));

    public static CheckResponse ToResponse(this PlanEvaluation evaluation) => new(
        evaluation.IsFeasible,
        evaluation.PeopleFed,
        [.. evaluation.Ingredients.Select(ToDto)],
        [.. evaluation.Shortages.Select(ToDto)]);

    public static OptimiseResponse ToResponse(
        this OptimisationOutcome outcome, IMealPlanSolver solver, ITieBreakRule tieBreak) => new(
        solver.Name,
        tieBreak.Name,
        outcome.IsOptimal,
        outcome.Plans[0].PeopleFed,
        outcome.SolveTime.TotalMilliseconds,
        outcome.NodesVisited,
        new BestPlanDto(
            [.. outcome.Explanation.Dishes.Select(d => new DishDto(d.Recipe, d.Count, d.PeopleFed))],
            [.. outcome.Plans[0].Ingredients.Select(ToDto)]),
        outcome.IsOptimal ? [.. outcome.Plans.Select(p => new PlanDto(p.Plan.Counts))] : [],
        [.. outcome.Explanation.Limiting.Select(i => i.Name)],
        [.. outcome.Explanation.ExtraUnitGains.Select(g => new ExtraUnitGainDto(g.Ingredient.Name, g.ExtraPeopleFed))],
        outcome.Explanation.Text);

    public static TargetResponse ToResponse(
        this TargetOutcome outcome, MealProblem problem, ITieBreakRule tieBreak) => new(
        outcome.Target,
        outcome.IsExactMatch,
        outcome.PeopleFed,
        outcome.MaxPeopleFed,
        tieBreak.Name,
        outcome.SolveTime.TotalMilliseconds,
        outcome.NodesVisited,
        new BestPlanDto(
            [.. problem.Recipes
                .Where(r => outcome.Plans[0].Plan.CountOf(r.Name) > 0)
                .Select(r => new DishDto(
                    r.Name,
                    outcome.Plans[0].Plan.CountOf(r.Name),
                    (long)r.Feeds * outcome.Plans[0].Plan.CountOf(r.Name)))],
            [.. outcome.Plans[0].Ingredients.Select(ToDto)]),
        [.. outcome.Plans.Skip(1).Select(p => new PlanDto(p.Plan.Counts))],
        outcome.Explanation);

    private static IngredientUsageDto ToDto(IngredientUsage usage) =>
        new(usage.Ingredient.Name, usage.Available, usage.Used, usage.Leftover, usage.Shortfall);
}
