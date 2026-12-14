namespace RecipeOptimiser.Domain.Validation;

/// <summary>One broken validation rule.</summary>
/// <param name="Field">Path to the offending value, such as <c>recipes[1].feeds</c>.</param>
/// <param name="Message">What is wrong, in plain language.</param>
public sealed record ValidationError(string Field, string Message);
