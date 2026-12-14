using RecipeOptimiser.Domain.Validation;

namespace RecipeOptimiser.Domain.Feasibility;

/// <summary>
/// The single source of truth for ingredient accounting. Solvers check their answers against it.
/// </summary>
public static class PlanEvaluator
{
    /// <summary>Works out what a plan uses and feeds.</summary>
    /// <param name="problem">The recipes and pantry to evaluate against.</param>
    /// <param name="plan">The plan. It does not have to be feasible.</param>
    /// <exception cref="DomainValidationException">
    /// The plan names a recipe that does not exist, or its counts are too large to add up.
    /// </exception>
    public static PlanEvaluation Evaluate(MealProblem problem, MealPlan plan)
    {
        var recipes = problem.Recipes.ToDictionary(r => r.Name, StringComparer.OrdinalIgnoreCase);

        var unknown = plan.Counts.Keys
            .Where(name => !recipes.ContainsKey(name))
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(name => new ValidationError($"counts.{name}", $"There is no recipe called '{name}'."))
            .ToArray();

        if (unknown.Length > 0)
        {
            throw new DomainValidationException(unknown);
        }

        var used = new Dictionary<Ingredient, long>();
        long peopleFed = 0;

        try
        {
            foreach (var (name, count) in plan.Counts)
            {
                var recipe = recipes[name];
                peopleFed = checked(peopleFed + (long)recipe.Feeds * count);

                foreach (var (ingredient, quantity) in recipe.Ingredients)
                {
                    used[ingredient] = checked(used.GetValueOrDefault(ingredient) + (long)quantity * count);
                }
            }
        }
        catch (OverflowException)
        {
            throw new DomainValidationException([new("counts", "The counts are too large to add up.")]);
        }

        return new PlanEvaluation(
            plan,
            peopleFed,
            [.. problem.Pantry.Stock.Select(s =>
                new IngredientUsage(s.Ingredient, s.Quantity, used.GetValueOrDefault(s.Ingredient)))]);
    }
}
