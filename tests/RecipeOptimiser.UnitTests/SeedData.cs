using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Seeding;

namespace RecipeOptimiser.UnitTests;

internal static class SeedData
{
    public static MealProblem Load() => SeedDataLoader.Load(
        Path.Combine(AppContext.BaseDirectory, "data", "recipes.json"),
        Path.Combine(AppContext.BaseDirectory, "data", "pantry.json"));
}
