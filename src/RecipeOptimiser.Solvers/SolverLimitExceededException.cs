namespace RecipeOptimiser.Solvers;

/// <summary>Thrown when a problem is too large for the chosen solver.</summary>
/// <param name="message">What limit was reached.</param>
public sealed class SolverLimitExceededException(string message) : Exception(message);
