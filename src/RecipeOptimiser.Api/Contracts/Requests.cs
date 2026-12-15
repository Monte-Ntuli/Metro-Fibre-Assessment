namespace RecipeOptimiser.Api.Contracts;

/// <summary>A recipe.</summary>
/// <param name="Name">The dish name.</param>
/// <param name="Feeds">People fed by making it once.</param>
/// <param name="Ingredients">Units of each ingredient it uses.</param>
public sealed record RecipeDto(string? Name, int? Feeds, Dictionary<string, int>? Ingredients);

/// <summary>A request to find the plan that feeds the most people.</summary>
/// <param name="Pantry">Units in stock of each ingredient. Use 0 for one there is none of.</param>
/// <param name="Recipes">The recipes to choose from. Omit to use the seeded recipes.</param>
/// <param name="Solver">A solver name from <c>GET /api/v1/solvers</c>. Omit for the default.</param>
/// <param name="TieBreak">A tie-break rule name. Omit for the default.</param>
public sealed record OptimiseRequest(
    Dictionary<string, int>? Pantry,
    List<RecipeDto?>? Recipes = null,
    string? Solver = null,
    string? TieBreak = null);

/// <summary>A request to check a plan built by hand.</summary>
/// <param name="Pantry">Units in stock of each ingredient.</param>
/// <param name="Counts">How many times to make each recipe, by name.</param>
/// <param name="Recipes">The recipes the names refer to. Omit to use the seeded recipes.</param>
public sealed record CheckRequest(
    Dictionary<string, int>? Pantry,
    Dictionary<string, int>? Counts,
    List<RecipeDto?>? Recipes = null);

/// <summary>A request to feed an exact number of people.</summary>
/// <param name="People">How many people to feed.</param>
/// <param name="Pantry">Units in stock of each ingredient.</param>
/// <param name="Recipes">The recipes to choose from. Omit to use the seeded recipes.</param>
/// <param name="TieBreak">A tie-break rule name. Omit for the default.</param>
public sealed record TargetRequest(
    int? People,
    Dictionary<string, int>? Pantry,
    List<RecipeDto?>? Recipes = null,
    string? TieBreak = null);
