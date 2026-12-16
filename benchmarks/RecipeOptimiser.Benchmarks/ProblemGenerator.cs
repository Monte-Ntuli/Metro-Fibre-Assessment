using RecipeOptimiser.Domain;

namespace RecipeOptimiser.Benchmarks;

/// <summary>Builds the larger problems. The same size and seed always give the same problem.</summary>
public static class ProblemGenerator
{
    public static MealProblem Create(int recipes, int ingredients, int stock, int seed)
    {
        var random = new Random(seed);
        var all = Enumerable.Range(1, ingredients).Select(i => new Ingredient($"Ingredient {i}")).ToArray();

        var pantry = new Pantry(all.Select(i => new IngredientQuantity(i, stock)));

        var dishes = Enumerable.Range(1, recipes).Select(r =>
        {
            // Two to four ingredients each, like the reference recipes.
            var count = Math.Min(ingredients, random.Next(2, 5));
            var chosen = all.ToArray();
            random.Shuffle(chosen);

            var uses = chosen.Take(count).Select(i => new IngredientQuantity(i, random.Next(1, 4))).ToList();

            // A wide range of "feeds", so that problems do not tie in thousands of ways.
            return new Recipe($"Recipe {r}", random.Next(5, 60), uses);
        }).ToList();

        return new MealProblem(dishes, pantry);
    }
}
