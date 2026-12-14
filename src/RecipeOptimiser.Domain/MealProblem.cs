using System.Collections.Immutable;
using RecipeOptimiser.Domain.Validation;

namespace RecipeOptimiser.Domain;

/// <summary>
/// A consistent set of recipes and pantry stock: recipe names are unique, and every ingredient
/// a recipe uses is listed in the pantry, with a quantity of zero if there is none.
/// </summary>
public sealed class MealProblem
{
    /// <summary>Combines recipes with a pantry.</summary>
    /// <param name="recipes">The recipes that can be cooked.</param>
    /// <param name="pantry">The stock available.</param>
    /// <exception cref="DomainValidationException">A rule is broken.</exception>
    public MealProblem(IEnumerable<Recipe> recipes, Pantry pantry)
    {
        Recipes = [.. recipes];
        Pantry = pantry;

        var errors = new List<ValidationError>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < Recipes.Length; i++)
        {
            var recipe = Recipes[i];

            if (!names.Add(recipe.Name))
            {
                errors.Add(new($"recipes[{i}].name", $"Another recipe is already called '{recipe.Name}'."));
            }

            foreach (var (ingredient, _) in recipe.Ingredients)
            {
                if (!pantry.Lists(ingredient))
                {
                    errors.Add(new(
                        $"recipes[{i}].ingredients.{ingredient.Name}",
                        $"The pantry does not list '{ingredient.Name}'."));
                }
            }
        }

        if (errors.Count > 0)
        {
            throw new DomainValidationException(errors);
        }
    }

    /// <summary>The recipes, in the order given.</summary>
    public ImmutableArray<Recipe> Recipes { get; }

    /// <summary>The stock available.</summary>
    public Pantry Pantry { get; }
}
