using RecipeOptimiser.Domain.Validation;

namespace RecipeOptimiser.Domain;

/// <summary>An ingredient, identified by its name regardless of letter case.</summary>
public sealed class Ingredient : IEquatable<Ingredient>
{
    /// <summary>Creates an ingredient.</summary>
    /// <param name="name">The ingredient's name. Surrounding spaces are removed.</param>
    /// <exception cref="DomainValidationException">The name is blank.</exception>
    public Ingredient(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainValidationException([new("name", "An ingredient needs a name.")]);
        }

        Name = name.Trim();
    }

    /// <summary>The ingredient's name.</summary>
    public string Name { get; }

    /// <inheritdoc />
    public bool Equals(Ingredient? other) =>
        other is not null && string.Equals(Name, other.Name, StringComparison.OrdinalIgnoreCase);

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as Ingredient);

    /// <inheritdoc />
    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Name);

    /// <inheritdoc />
    public override string ToString() => Name;
}
