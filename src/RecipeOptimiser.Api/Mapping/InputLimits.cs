namespace RecipeOptimiser.Api.Mapping;

/// <summary>The largest request the API accepts, to keep one caller from tying up the server.</summary>
public static class InputLimits
{
    /// <summary>Most recipes in a request.</summary>
    public const int MaxRecipes = 30;

    /// <summary>Most ingredients in the pantry.</summary>
    public const int MaxIngredients = 30;

    /// <summary>Largest quantity, "feeds" value or dish count.</summary>
    public const int MaxNumber = 1_000_000;
}
