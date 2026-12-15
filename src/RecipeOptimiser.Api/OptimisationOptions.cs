namespace RecipeOptimiser.Api;

/// <summary>Settings for optimising.</summary>
public sealed class OptimisationOptions
{
    /// <summary>The longest one request may spend solving.</summary>
    public TimeSpan TimeLimit { get; set; } = TimeSpan.FromSeconds(10);
}
