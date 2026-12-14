using System.Collections.Immutable;

namespace RecipeOptimiser.Domain.Feasibility;

/// <summary>What a meal plan uses, leaves over and feeds, and whether it can be cooked.</summary>
public sealed class PlanEvaluation
{
    internal PlanEvaluation(MealPlan plan, long peopleFed, ImmutableArray<IngredientUsage> ingredients)
    {
        Plan = plan;
        PeopleFed = peopleFed;
        Ingredients = ingredients;
        Shortages = [.. ingredients.Where(i => i.Shortfall > 0)];
    }

    /// <summary>The plan that was evaluated.</summary>
    public MealPlan Plan { get; }

    /// <summary>People the plan would feed. Only achievable if the plan is feasible.</summary>
    public long PeopleFed { get; }

    /// <summary>Usage of every ingredient in the pantry, in pantry order.</summary>
    public ImmutableArray<IngredientUsage> Ingredients { get; }

    /// <summary>The ingredients there is not enough of. Empty if the plan is feasible.</summary>
    public ImmutableArray<IngredientUsage> Shortages { get; }

    /// <summary>Whether the pantry holds enough of every ingredient.</summary>
    public bool IsFeasible => Shortages.IsEmpty;
}
