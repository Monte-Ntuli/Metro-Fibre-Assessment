using System.Text.Json;
using RecipeOptimiser.Domain.Validation;

namespace RecipeOptimiser.Domain.Seeding;

/// <summary>Reads recipes and pantry stock from JSON, reporting every problem found.</summary>
public static class SeedDataLoader
{
    /// <summary>Loads a meal problem from a recipe file and a pantry file.</summary>
    /// <param name="recipesPath">Path to the recipe JSON file.</param>
    /// <param name="pantryPath">Path to the pantry JSON file.</param>
    /// <exception cref="DomainValidationException">The data is malformed or breaks a rule.</exception>
    public static MealProblem Load(string recipesPath, string pantryPath) =>
        Parse(File.ReadAllText(recipesPath), File.ReadAllText(pantryPath));

    /// <summary>Parses a meal problem from recipe JSON and pantry JSON.</summary>
    /// <param name="recipesJson">An object with a <c>recipes</c> array.</param>
    /// <param name="pantryJson">An object with an <c>ingredients</c> object of name and quantity.</param>
    /// <exception cref="DomainValidationException">The data is malformed or breaks a rule.</exception>
    public static MealProblem Parse(string recipesJson, string pantryJson)
    {
        var errors = new List<ValidationError>();
        var recipes = ParseRecipes(recipesJson, errors);
        var pantry = ParsePantry(pantryJson, errors);

        // Cross-checks only make sense once every recipe and the pantry are valid on their own.
        if (errors.Count > 0 || pantry is null)
        {
            throw new DomainValidationException(errors);
        }

        return new MealProblem(recipes, pantry);
    }

    private static List<Recipe> ParseRecipes(string json, List<ValidationError> errors)
    {
        var recipes = new List<Recipe>();
        using var document = ParseDocument(json, "recipes", errors);

        if (document is null)
        {
            return recipes;
        }

        if (!TryGetProperty(document.RootElement, "recipes", JsonValueKind.Array, out var array))
        {
            errors.Add(new("recipes", "Expected an array of recipes."));
            return recipes;
        }

        var index = 0;
        foreach (var element in array.EnumerateArray())
        {
            var path = $"recipes[{index++}]";
            var errorsBefore = errors.Count;

            if (element.ValueKind != JsonValueKind.Object)
            {
                errors.Add(new(path, "Expected a recipe object."));
                continue;
            }

            var name = string.Empty;
            if (TryGetProperty(element, "name", JsonValueKind.String, out var nameElement))
            {
                name = nameElement.GetString()!;
            }
            else
            {
                errors.Add(new($"{path}.name", "A recipe needs a name."));
            }

            var feeds = 0;
            if (!TryGetProperty(element, "feeds", JsonValueKind.Number, out var feedsElement)
                || !feedsElement.TryGetInt32(out feeds))
            {
                errors.Add(new($"{path}.feeds", "Expected a whole number of people."));
            }

            var ingredients = ParseIngredients(element, path, errors);

            // Skip the domain rules if a value could not be read, to avoid reporting it twice.
            if (errors.Count == errorsBefore)
            {
                Collect(errors, path, () => recipes.Add(new Recipe(name, feeds, ingredients)));
            }
        }

        return recipes;
    }

    private static Pantry? ParsePantry(string json, List<ValidationError> errors)
    {
        using var document = ParseDocument(json, "pantry", errors);

        if (document is null)
        {
            return null;
        }

        var errorsBefore = errors.Count;
        var stock = ParseIngredients(document.RootElement, "pantry", errors);
        Pantry? pantry = null;

        if (errors.Count == errorsBefore)
        {
            Collect(errors, "pantry", () => pantry = new Pantry(stock));
        }

        return pantry;
    }

    private static List<IngredientQuantity> ParseIngredients(
        JsonElement owner, string path, List<ValidationError> errors)
    {
        var result = new List<IngredientQuantity>();

        if (!TryGetProperty(owner, "ingredients", JsonValueKind.Object, out var ingredients))
        {
            errors.Add(new($"{path}.ingredients", "Expected an object of ingredient names and quantities."));
            return result;
        }

        foreach (var property in ingredients.EnumerateObject())
        {
            var field = $"{path}.ingredients.{property.Name}";

            if (string.IsNullOrWhiteSpace(property.Name))
            {
                errors.Add(new(field, "An ingredient needs a name."));
            }
            else if (property.Value.ValueKind != JsonValueKind.Number
                || !property.Value.TryGetInt32(out var quantity))
            {
                errors.Add(new(field, "Expected a whole number."));
            }
            else
            {
                result.Add(new(new Ingredient(property.Name), quantity));
            }
        }

        return result;
    }

    private static JsonDocument? ParseDocument(string json, string field, List<ValidationError> errors)
    {
        try
        {
            return JsonDocument.Parse(json);
        }
        catch (JsonException exception)
        {
            errors.Add(new(field, $"Not valid JSON: {exception.Message}"));
            return null;
        }
    }

    private static bool TryGetProperty(
        JsonElement owner, string name, JsonValueKind kind, out JsonElement value)
    {
        value = default;
        return owner.ValueKind == JsonValueKind.Object
            && owner.TryGetProperty(name, out value)
            && value.ValueKind == kind;
    }

    private static void Collect(List<ValidationError> errors, string path, Action create)
    {
        try
        {
            create();
        }
        catch (DomainValidationException exception)
        {
            errors.AddRange(exception.Errors.Select(e => e with { Field = $"{path}.{e.Field}" }));
        }
    }
}
