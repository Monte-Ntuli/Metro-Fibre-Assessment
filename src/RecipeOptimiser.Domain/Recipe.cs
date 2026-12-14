using System.Collections.Immutable;
using RecipeOptimiser.Domain.Validation;

namespace RecipeOptimiser.Domain;

/// <summary>A dish, the number of people it feeds and the ingredients it uses.</summary>
public sealed class Recipe
{
    /// <summary>Creates a recipe.</summary>
    /// <param name="name">The dish name.</param>
    /// <param name="feeds">People fed by making it once. Must be positive.</param>
    /// <param name="ingredients">At least one ingredient, each listed once with a positive quantity.</param>
    /// <exception cref="DomainValidationException">A rule is broken.</exception>
    public Recipe(string name, int feeds, IEnumerable<IngredientQuantity> ingredients)
    {
        Ingredients = [.. ingredients];
        var errors = new List<ValidationError>();

        if (string.IsNullOrWhiteSpace(name))
        {
            errors.Add(new("name", "A recipe needs a name."));
        }

        if (feeds <= 0)
        {
            errors.Add(new("feeds", "A recipe must feed at least one person."));
        }

        if (Ingredients.IsEmpty)
        {
            errors.Add(new("ingredients", "A recipe needs at least one ingredient."));
        }

        var seen = new HashSet<Ingredient>();
        foreach (var (ingredient, quantity) in Ingredients)
        {
            if (!seen.Add(ingredient))
            {
                errors.Add(new($"ingredients.{ingredient.Name}", "The ingredient is listed more than once."));
            }

            if (quantity <= 0)
            {
                errors.Add(new($"ingredients.{ingredient.Name}", "The quantity must be positive."));
            }
        }

        if (errors.Count > 0)
        {
            throw new DomainValidationException(errors);
        }

        Name = name.Trim();
        Feeds = feeds;
    }

    /// <summary>The dish name.</summary>
    public string Name { get; }

    /// <summary>People fed by making the recipe once.</summary>
    public int Feeds { get; }

    /// <summary>The ingredients used by making the recipe once, in the order given.</summary>
    public ImmutableArray<IngredientQuantity> Ingredients { get; }

    /// <summary>Returns how much of an ingredient the recipe uses, or zero if it uses none.</summary>
    /// <param name="ingredient">The ingredient to look up.</param>
    public int QuantityOf(Ingredient ingredient) =>
        Ingredients.FirstOrDefault(i => i.Ingredient.Equals(ingredient))?.Quantity ?? 0;

    /// <inheritdoc />
    public override string ToString() => Name;
}
