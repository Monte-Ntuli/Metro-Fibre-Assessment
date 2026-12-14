using System.Collections.Immutable;
using RecipeOptimiser.Domain.Validation;

namespace RecipeOptimiser.Domain;

/// <summary>The stock available to cook with.</summary>
public sealed class Pantry
{
    /// <summary>Creates a pantry. It may be empty, and any quantity may be zero.</summary>
    /// <param name="stock">Each ingredient once, with a quantity of zero or more.</param>
    /// <exception cref="DomainValidationException">A rule is broken.</exception>
    public Pantry(IEnumerable<IngredientQuantity> stock)
    {
        Stock = [.. stock];
        var errors = new List<ValidationError>();
        var seen = new HashSet<Ingredient>();

        foreach (var (ingredient, quantity) in Stock)
        {
            if (!seen.Add(ingredient))
            {
                errors.Add(new($"ingredients.{ingredient.Name}", "The ingredient is listed more than once."));
            }

            if (quantity < 0)
            {
                errors.Add(new($"ingredients.{ingredient.Name}", "The quantity cannot be negative."));
            }
        }

        if (errors.Count > 0)
        {
            throw new DomainValidationException(errors);
        }
    }

    /// <summary>The stock, in the order given.</summary>
    public ImmutableArray<IngredientQuantity> Stock { get; }

    /// <summary>Whether the pantry lists the ingredient, even with none in stock.</summary>
    /// <param name="ingredient">The ingredient to look up.</param>
    public bool Lists(Ingredient ingredient) => Stock.Any(s => s.Ingredient.Equals(ingredient));

    /// <summary>Returns the stock of an ingredient, or zero if it is not listed.</summary>
    /// <param name="ingredient">The ingredient to look up.</param>
    public int QuantityOf(Ingredient ingredient) =>
        Stock.FirstOrDefault(s => s.Ingredient.Equals(ingredient))?.Quantity ?? 0;
}
