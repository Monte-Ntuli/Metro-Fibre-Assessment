namespace RecipeOptimiser.Domain;

/// <summary>
/// An amount of one ingredient. The type that holds it decides which amounts are allowed.
/// </summary>
/// <param name="Ingredient">The ingredient.</param>
/// <param name="Quantity">How many whole units.</param>
public sealed record IngredientQuantity(Ingredient Ingredient, int Quantity);
