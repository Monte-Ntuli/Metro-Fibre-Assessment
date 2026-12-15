namespace RecipeOptimiser.Api.Contracts;

/// <summary>The default stock.</summary>
/// <param name="Pantry">Units in stock of each ingredient.</param>
public sealed record PantryResponse(IReadOnlyDictionary<string, int> Pantry);

/// <summary>A solver on offer.</summary>
/// <param name="Name">The name to send when optimising.</param>
/// <param name="IsExact">Whether it is guaranteed to find the maximum.</param>
public sealed record SolverDto(string Name, bool IsExact);

/// <summary>The choices available when optimising.</summary>
/// <param name="Solvers">The solvers.</param>
/// <param name="TieBreakRules">The tie-break rule names.</param>
/// <param name="DefaultSolver">The solver used if none is sent.</param>
/// <param name="DefaultTieBreak">The rule used if none is sent.</param>
public sealed record SolversResponse(
    IReadOnlyList<SolverDto> Solvers,
    IReadOnlyList<string> TieBreakRules,
    string DefaultSolver,
    string DefaultTieBreak);

/// <summary>One dish in a plan.</summary>
/// <param name="Recipe">The recipe name.</param>
/// <param name="Count">How many to make.</param>
/// <param name="PeopleFed">People fed by all of them together.</param>
public sealed record DishDto(string Recipe, int Count, long PeopleFed);

/// <summary>What a plan needs of one ingredient.</summary>
/// <param name="Ingredient">The ingredient name.</param>
/// <param name="Available">Units in stock.</param>
/// <param name="Used">Units the plan needs.</param>
/// <param name="Leftover">Units left after cooking.</param>
/// <param name="Shortfall">Units missing.</param>
public sealed record IngredientUsageDto(string Ingredient, int Available, long Used, long Leftover, long Shortfall);

/// <summary>The recommended plan.</summary>
/// <param name="Dishes">What to cook.</param>
/// <param name="Ingredients">What it uses and leaves over.</param>
public sealed record BestPlanDto(IReadOnlyList<DishDto> Dishes, IReadOnlyList<IngredientUsageDto> Ingredients);

/// <summary>One of the plans that feed the same number of people.</summary>
/// <param name="Counts">How many times to make each recipe.</param>
public sealed record PlanDto(IReadOnlyDictionary<string, int> Counts);

/// <summary>What one more unit of an ingredient would be worth.</summary>
/// <param name="Ingredient">The ingredient name.</param>
/// <param name="ExtraPeopleFed">Extra people fed with one more unit.</param>
public sealed record ExtraUnitGainDto(string Ingredient, long ExtraPeopleFed);

/// <summary>The result of optimising.</summary>
/// <param name="Solver">The solver used.</param>
/// <param name="TieBreak">The tie-break rule used.</param>
/// <param name="IsOptimal">Whether the total is proven to be the maximum.</param>
/// <param name="PeopleFed">People fed by the recommended plan.</param>
/// <param name="SolveTimeMilliseconds">How long the solver took, not counting the explanation.</param>
/// <param name="NodesVisited">Search steps the solver took.</param>
/// <param name="BestPlan">The recommended plan.</param>
/// <param name="OptimalPlans">
/// Every plan reaching the maximum, the recommended one first. Empty for a solver that is not exact.
/// </param>
/// <param name="BindingIngredients">The ingredients that limit the result.</param>
/// <param name="ExtraUnitGains">The worth of one more unit of each, or empty if not worked out.</param>
/// <param name="Explanation">The recommended plan in plain language.</param>
public sealed record OptimiseResponse(
    string Solver,
    string TieBreak,
    bool IsOptimal,
    long PeopleFed,
    double SolveTimeMilliseconds,
    long NodesVisited,
    BestPlanDto BestPlan,
    IReadOnlyList<PlanDto> OptimalPlans,
    IReadOnlyList<string> BindingIngredients,
    IReadOnlyList<ExtraUnitGainDto> ExtraUnitGains,
    string Explanation);

/// <summary>Whether a hand-built plan can be cooked.</summary>
/// <param name="IsFeasible">Whether there is enough of every ingredient.</param>
/// <param name="PeopleFed">People the plan would feed, if it can be cooked.</param>
/// <param name="Ingredients">What it uses and leaves over.</param>
/// <param name="Shortages">The ingredients there is not enough of.</param>
public sealed record CheckResponse(
    bool IsFeasible,
    long PeopleFed,
    IReadOnlyList<IngredientUsageDto> Ingredients,
    IReadOnlyList<IngredientUsageDto> Shortages);

/// <summary>The plan for a number of people.</summary>
/// <param name="TargetPeople">The number asked for.</param>
/// <param name="IsExactMatch">Whether the plan feeds exactly that many.</param>
/// <param name="PeopleFed">People fed by the plan. Differs from the target when it cannot be met.</param>
/// <param name="MaxPeopleFed">The most the stock can feed.</param>
/// <param name="TieBreak">The tie-break rule used.</param>
/// <param name="SolveTimeMilliseconds">How long the search took.</param>
/// <param name="NodesVisited">Search steps the search took.</param>
/// <param name="BestPlan">The recommended plan.</param>
/// <param name="OtherPlans">The other plans feeding the same number.</param>
/// <param name="Explanation">The recommended plan in plain language.</param>
public sealed record TargetResponse(
    long TargetPeople,
    bool IsExactMatch,
    long PeopleFed,
    long MaxPeopleFed,
    string TieBreak,
    double SolveTimeMilliseconds,
    long NodesVisited,
    BestPlanDto BestPlan,
    IReadOnlyList<PlanDto> OtherPlans,
    string Explanation);
