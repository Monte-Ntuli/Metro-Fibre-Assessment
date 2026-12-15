using RecipeOptimiser.Api.Contracts;
using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Validation;

namespace RecipeOptimiser.Api.Mapping;

/// <summary>
/// Turns request bodies into domain objects. The domain holds the rules; this adds the size limits
/// and names each error after the request field it came from.
/// </summary>
internal sealed class RequestReader
{
    private readonly List<ValidationError> _errors = [];

    public void Add(string field, string message) => _errors.Add(new(field, message));

    public void ThrowIfInvalid()
    {
        if (_errors.Count > 0)
        {
            throw new DomainValidationException(_errors);
        }
    }

    public MealProblem ReadProblem(
        Dictionary<string, int>? pantryStock, List<RecipeDto?>? recipeDtos, MealProblem seeded)
    {
        var pantry = ReadPantry(pantryStock);
        var recipes = recipeDtos is null ? [.. seeded.Recipes] : ReadRecipes(recipeDtos);
        ThrowIfInvalid();

        // With the seeded recipes, a missing ingredient is the pantry's fault, so say so there.
        if (recipeDtos is null)
        {
            foreach (var group in recipes
                .SelectMany(r => r.Ingredients, (recipe, i) => (recipe, i.Ingredient))
                .Where(x => !pantry!.Lists(x.Ingredient))
                .GroupBy(x => x.Ingredient))
            {
                Add(
                    $"pantry.{group.Key}",
                    $"Needed by {string.Join(", ", group.Select(x => x.recipe.Name))}. Use 0 if there is none.");
            }

            ThrowIfInvalid();
        }

        return new MealProblem(recipes, pantry!);
    }

    public MealPlan ReadPlan(Dictionary<string, int>? counts)
    {
        if (counts is null)
        {
            Add("counts", "Dish counts are required.");
        }
        else
        {
            foreach (var (name, count) in counts.Where(c => c.Value > InputLimits.MaxNumber))
            {
                Add($"counts.{name}", $"The count cannot be more than {InputLimits.MaxNumber:N0}.");
            }
        }

        ThrowIfInvalid();
        return new MealPlan(counts!);
    }

    private Pantry? ReadPantry(Dictionary<string, int>? stock)
    {
        if (stock is null)
        {
            Add("pantry", "A pantry is required.");
            return null;
        }

        if (stock.Count > InputLimits.MaxIngredients)
        {
            Add("pantry", $"No more than {InputLimits.MaxIngredients} ingredients are accepted.");
            return null;
        }

        var errorsBefore = _errors.Count;
        var quantities = ReadQuantities(stock, "pantry");
        Pantry? pantry = null;

        if (_errors.Count == errorsBefore)
        {
            // The domain calls these "ingredients.X"; in a request they are "pantry.X".
            Collect(() => pantry = new Pantry(quantities), field => "pantry" + field["ingredients".Length..]);
        }

        return pantry;
    }

    private List<Recipe> ReadRecipes(List<RecipeDto?> dtos)
    {
        var recipes = new List<Recipe>();

        if (dtos.Count > InputLimits.MaxRecipes)
        {
            Add("recipes", $"No more than {InputLimits.MaxRecipes} recipes are accepted.");
            return recipes;
        }

        for (var i = 0; i < dtos.Count; i++)
        {
            var path = $"recipes[{i}]";

            if (dtos[i] is not { } dto)
            {
                Add(path, "Expected a recipe.");
                continue;
            }

            var errorsBefore = _errors.Count;

            if (dto.Feeds is null)
            {
                Add($"{path}.feeds", "Expected a whole number of people.");
            }
            else if (dto.Feeds > InputLimits.MaxNumber)
            {
                Add($"{path}.feeds", $"A recipe cannot feed more than {InputLimits.MaxNumber:N0}.");
            }

            var ingredients = ReadQuantities(dto.Ingredients ?? [], $"{path}.ingredients");

            if (_errors.Count == errorsBefore)
            {
                Collect(
                    () => recipes.Add(new Recipe(dto.Name ?? string.Empty, dto.Feeds!.Value, ingredients)),
                    field => $"{path}.{field}");
            }
        }

        return recipes;
    }

    private List<IngredientQuantity> ReadQuantities(Dictionary<string, int> quantities, string path)
    {
        var result = new List<IngredientQuantity>();

        foreach (var (name, quantity) in quantities)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                Add(path, "An ingredient needs a name.");
            }
            else if (quantity > InputLimits.MaxNumber)
            {
                Add($"{path}.{name}", $"The quantity cannot be more than {InputLimits.MaxNumber:N0}.");
            }
            else
            {
                result.Add(new(new Ingredient(name), quantity));
            }
        }

        return result;
    }

    private void Collect(Action create, Func<string, string> rename)
    {
        try
        {
            create();
        }
        catch (DomainValidationException exception)
        {
            _errors.AddRange(exception.Errors.Select(e => e with { Field = rename(e.Field) }));
        }
    }
}
