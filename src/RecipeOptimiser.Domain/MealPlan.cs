using System.Collections.Immutable;
using RecipeOptimiser.Domain.Validation;

namespace RecipeOptimiser.Domain;

/// <summary>
/// How many times to make each recipe. Recipes with a count of zero are not stored, so two plans
/// that cook the same dishes are equal.
/// </summary>
public sealed class MealPlan : IEquatable<MealPlan>
{
    /// <summary>Creates a meal plan.</summary>
    /// <param name="counts">Recipe names with a count of zero or more, each name once.</param>
    /// <exception cref="DomainValidationException">A rule is broken.</exception>
    public MealPlan(IEnumerable<KeyValuePair<string, int>> counts)
    {
        var errors = new List<ValidationError>();
        var builder = ImmutableDictionary.CreateBuilder<string, int>(StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (name, count) in counts)
        {
            if (!seen.Add(name))
            {
                errors.Add(new($"counts.{name}", "The recipe is listed more than once."));
            }
            else if (count < 0)
            {
                errors.Add(new($"counts.{name}", "The count cannot be negative."));
            }
            else if (count > 0)
            {
                builder.Add(name, count);
            }
        }

        if (errors.Count > 0)
        {
            throw new DomainValidationException(errors);
        }

        Counts = builder.ToImmutable();
    }

    /// <summary>The plan that cooks nothing.</summary>
    public static MealPlan Empty { get; } = new([]);

    /// <summary>The recipes to cook, by name, with counts above zero.</summary>
    public ImmutableDictionary<string, int> Counts { get; }

    /// <summary>Returns how many times a recipe is made.</summary>
    /// <param name="recipeName">The recipe name.</param>
    public int CountOf(string recipeName) => Counts.GetValueOrDefault(recipeName);

    /// <inheritdoc />
    public bool Equals(MealPlan? other) =>
        other is not null
        && Counts.Count == other.Counts.Count
        && Counts.All(c => other.CountOf(c.Key) == c.Value);

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as MealPlan);

    /// <inheritdoc />
    public override int GetHashCode() =>
        Counts.Aggregate(0, (hash, c) =>
            hash ^ HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(c.Key), c.Value));
}
