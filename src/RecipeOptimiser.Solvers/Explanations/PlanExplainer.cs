using System.Collections.Immutable;
using System.Text;
using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Feasibility;

namespace RecipeOptimiser.Solvers.Explanations;

/// <summary>Explains a plan in plain language.</summary>
public static class PlanExplainer
{
    /// <summary>
    /// Works out how many more people could be fed with one more unit of each ingredient, by
    /// solving again with the extra unit. This costs one solve per ingredient, plus one.
    /// </summary>
    /// <param name="problem">The problem to vary.</param>
    /// <param name="solver">An exact solver; a heuristic would give misleading differences.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <exception cref="ArgumentException">The solver is not exact.</exception>
    public static ImmutableArray<ExtraUnitGain> ExtraUnitGains(
        MealProblem problem, IMealPlanSolver solver, CancellationToken cancellationToken = default)
    {
        if (!solver.IsExact)
        {
            throw new ArgumentException("An exact solver is needed.", nameof(solver));
        }

        var best = solver.Solve(problem, cancellationToken).PeopleFed;
        var stock = problem.Pantry.Stock;

        return
        [
            .. stock.Select((item, i) =>
            {
                // Stock already at the largest number there is cannot be raised.
                if (item.Quantity == int.MaxValue)
                {
                    return new ExtraUnitGain(item.Ingredient, 0);
                }

                var pantry = new Pantry(stock.SetItem(i, item with { Quantity = item.Quantity + 1 }));
                var more = solver.Solve(new MealProblem(problem.Recipes, pantry), cancellationToken);

                return new ExtraUnitGain(item.Ingredient, more.PeopleFed - best);
            }),
        ];
    }

    /// <summary>Explains a feasible plan.</summary>
    /// <param name="problem">The problem the plan belongs to.</param>
    /// <param name="plan">The plan's evaluation.</param>
    /// <param name="isOptimal">Whether an exact solver found the plan.</param>
    /// <param name="extraUnitGains">From <see cref="ExtraUnitGains"/>, if wanted.</param>
    /// <exception cref="ArgumentException">The plan is not feasible.</exception>
    public static PlanExplanation Explain(
        MealProblem problem,
        PlanEvaluation plan,
        bool isOptimal,
        ImmutableArray<ExtraUnitGain> extraUnitGains = default)
    {
        if (!plan.IsFeasible)
        {
            throw new ArgumentException("Only a plan that can be cooked can be explained.", nameof(plan));
        }

        var gains = extraUnitGains.IsDefault ? [] : extraUnitGains;

        ImmutableArray<DishSummary> dishes =
        [
            .. problem.Recipes
                .Where(r => plan.Plan.CountOf(r.Name) > 0)
                .Select(r => new DishSummary(
                    r.Name, plan.Plan.CountOf(r.Name), (long)r.Feeds * plan.Plan.CountOf(r.Name))),
        ];

        ImmutableArray<IngredientQuantity> leftovers =
        [
            .. plan.Ingredients
                .Where(i => i.Leftover > 0)
                .Select(i => new IngredientQuantity(i.Ingredient, (int)i.Leftover)),
        ];

        ImmutableArray<Ingredient> usedUp =
        [
            .. plan.Ingredients.Where(i => i.Available > 0 && i.Leftover == 0).Select(i => i.Ingredient),
        ];

        ImmutableArray<Ingredient> worthBuying =
            [.. gains.Where(g => g.ExtraPeopleFed > 0).Select(g => g.Ingredient)];

        return new PlanExplanation
        {
            Dishes = dishes,
            Leftovers = leftovers,
            UsedUp = usedUp,
            ExtraUnitGains = gains,
            Limiting = worthBuying.IsEmpty ? usedUp : worthBuying,
            Text = Describe(plan.PeopleFed, isOptimal, dishes, leftovers, usedUp, gains),
        };
    }

    private static string Describe(
        long peopleFed,
        bool isOptimal,
        ImmutableArray<DishSummary> dishes,
        ImmutableArray<IngredientQuantity> leftovers,
        ImmutableArray<Ingredient> usedUp,
        ImmutableArray<ExtraUnitGain> gains)
    {
        var text = new StringBuilder();

        if (dishes.IsEmpty)
        {
            text.AppendLine(isOptimal
                ? "Nothing can be cooked with this stock."
                : "No dishes were chosen. This came from a rule of thumb, so it may be possible to do better.");
        }
        else
        {
            text.AppendLine(isOptimal
                ? $"This plan feeds {People(peopleFed)}, the most possible with this stock."
                : $"This plan feeds {People(peopleFed)}. It came from a rule of thumb, so more may be possible.");
            text.AppendLine("Cook:");

            foreach (var dish in dishes)
            {
                text.AppendLine($"- {dish.Count} × {dish.Recipe}, feeding {People(dish.PeopleFed)}");
            }
        }

        text.AppendLine(leftovers.IsEmpty
            ? "Nothing is left over."
            : $"Left over: {string.Join(", ", leftovers.Select(l => $"{l.Quantity} {l.Ingredient}"))}.");

        if (!usedUp.IsEmpty)
        {
            text.AppendLine($"Used up: {string.Join(", ", usedUp)}.");
        }

        foreach (var gain in gains.Where(g => g.ExtraPeopleFed > 0))
        {
            // The best plan for the larger stock can be a different one, so say so: this is why
            // an ingredient with some left over can still be worth buying.
            text.AppendLine(
                $"With one more {gain.Ingredient} in stock, the best plan would feed {gain.ExtraPeopleFed} more.");
        }

        if (!gains.IsEmpty && gains.All(g => g.ExtraPeopleFed <= 0))
        {
            text.AppendLine("No single extra unit of any ingredient would feed more people.");
        }

        return text.ToString().TrimEnd();
    }

    private static string People(long count) => count == 1 ? "1 person" : $"{count} people";
}
