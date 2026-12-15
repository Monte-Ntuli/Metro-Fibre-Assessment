namespace RecipeOptimiser.Solvers;

/// <summary>Limits shared by the exact solvers.</summary>
public static class SolverLimits
{
    /// <summary>
    /// The most equally good plans a solver will list. Some problems tie in millions of ways, which
    /// would exhaust memory.
    /// </summary>
    public const int MaxOptimalPlans = 1_000;

    internal static SolverLimitExceededException TooManyPlans() => new(
        $"More than {MaxOptimalPlans:N0} plans feed the same number of people: too many to list.");
}
