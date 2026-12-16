using FsCheck;
using FsCheck.Fluent;
using RecipeOptimiser.Domain;

namespace RecipeOptimiser.PropertyTests;

/// <summary>
/// Random problems, kept small enough for the exhaustive solver to check every one: at most 4
/// ingredients, 5 recipes, and 8 units of anything, so no recipe is made more than 8 times.
/// </summary>
public static class Generators
{
    public const int MaxStock = 8;

    /// <summary>Counts a plan may use, enough to cover everything the stock allows.</summary>
    public const int MaxCount = MaxStock;

    private static Gen<MealProblem> Problem { get; } =
        from ingredientCount in Gen.Choose(1, 4)
        let ingredients = Enumerable.Range(0, ingredientCount).Select(i => new Ingredient($"I{i}")).ToArray()
        from recipeCount in Gen.Choose(0, 5)
        from recipes in RecipeGen(ingredients).ArrayOf(recipeCount)
        from stock in Gen.Choose(0, MaxStock).ArrayOf(ingredientCount)
        select new MealProblem(
            recipes.Select((r, i) => new Recipe($"R{i}", r.Feeds, r.Uses)),
            new Pantry(ingredients.Select((ing, i) => new IngredientQuantity(ing, stock[i]))));

    private static Gen<(int Feeds, IngredientQuantity[] Uses)> RecipeGen(Ingredient[] ingredients) =>
        from feeds in Gen.Choose(1, 6)
        from chosen in Gen.Shuffle(ingredients)
        from used in Gen.Choose(1, ingredients.Length)
        from quantities in Gen.Choose(1, 3).ArrayOf(ingredients.Length)
        select (feeds, chosen.Take(used).Select((ing, i) => new IngredientQuantity(ing, quantities[i])).ToArray());

    public static Arbitrary<MealProblem> Problems() => Arb.From(Problem);

    /// <summary>A problem with a number of people to aim for, from 0 to a little past what is possible.</summary>
    public static Arbitrary<TargetCase> Targets() => Arb.From(
        from problem in Problem
        from target in Gen.Choose(0, 40)
        select new TargetCase(problem, target));

    /// <summary>A problem with an arbitrary plan for it, feasible or not.</summary>
    public static Arbitrary<PlanCase> Plans() => Arb.From(
        from problem in Problem
        from counts in Gen.Choose(0, MaxCount).ArrayOf(problem.Recipes.Length)
        select new PlanCase(problem, new MealPlan(problem.Recipes.Select((r, i) => KeyValuePair.Create(r.Name, counts[i])))));
}

/// <summary>A problem and a number of people to feed.</summary>
public sealed record TargetCase(MealProblem Problem, int Target);

/// <summary>A problem and a plan for it.</summary>
public sealed record PlanCase(MealProblem Problem, MealPlan Plan);
