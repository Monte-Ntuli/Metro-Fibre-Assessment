using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Seeding;
using RecipeOptimiser.Domain.Validation;

namespace RecipeOptimiser.UnitTests;

public class SeedDataLoaderTests
{
    private const string Pantry = """{ "ingredients": { "Dough": 10, "Meat": 0 } }""";

    private static MealProblem LoadSeedData() => SeedDataLoader.Load(
        Path.Combine(AppContext.BaseDirectory, "data", "recipes.json"),
        Path.Combine(AppContext.BaseDirectory, "data", "pantry.json"));

    private static string Recipes(params string[] recipes) =>
        $$"""{ "recipes": [ {{string.Join(',', recipes)}} ] }""";

    private static string[] ErrorFields(string recipes, string pantry = Pantry) =>
        Assert.Throws<DomainValidationException>(() => SeedDataLoader.Parse(recipes, pantry))
            .Errors.Select(e => e.Field).ToArray();

    [Theory]
    [InlineData("Burger", 1, 1, 1, 1, 1, 1, 0, 0)]
    [InlineData("Pie", 1, 2, 2, 0, 0, 0, 0, 0)]
    [InlineData("Sandwich", 1, 1, 0, 0, 0, 0, 1, 0)]
    [InlineData("Pasta", 2, 2, 1, 0, 1, 2, 0, 0)]
    [InlineData("Salad", 3, 0, 0, 2, 2, 2, 1, 1)]
    [InlineData("Pizza", 4, 3, 0, 0, 2, 3, 0, 1)]
    public void Seed_recipes_match_the_reference_table(
        string name, int feeds, int dough, int meat, int lettuce, int tomato, int cheese, int cucumber, int olives)
    {
        var recipe = Assert.Single(LoadSeedData().Recipes, r => r.Name == name);
        string[] ingredients = ["Dough", "Meat", "Lettuce", "Tomato", "Cheese", "Cucumber", "Olives"];

        Assert.Equal(feeds, recipe.Feeds);
        Assert.Equal(
            [dough, meat, lettuce, tomato, cheese, cucumber, olives],
            ingredients.Select(i => recipe.QuantityOf(new Ingredient(i))));
    }

    [Fact]
    public void Seed_pantry_matches_the_reference_stock()
    {
        var stock = LoadSeedData().Pantry.Stock.ToDictionary(s => s.Ingredient.Name, s => s.Quantity);

        Assert.Equal(
            new Dictionary<string, int>
            {
                ["Cucumber"] = 2, ["Olives"] = 2, ["Lettuce"] = 3, ["Meat"] = 6,
                ["Tomato"] = 6, ["Cheese"] = 8, ["Dough"] = 10,
            },
            stock);
    }

    [Theory]
    [InlineData("""{ "name": "Pie", "feeds": 0, "ingredients": { "Dough": 1 } }""", "recipes[0].feeds")]
    [InlineData("""{ "name": "Pie", "feeds": 1.5, "ingredients": { "Dough": 1 } }""", "recipes[0].feeds")]
    [InlineData("""{ "name": "Pie", "ingredients": { "Dough": 1 } }""", "recipes[0].feeds")]
    [InlineData("""{ "name": " ", "feeds": 1, "ingredients": { "Dough": 1 } }""", "recipes[0].name")]
    [InlineData("""{ "name": "Pie", "feeds": 1, "ingredients": {} }""", "recipes[0].ingredients")]
    [InlineData("""{ "name": "Pie", "feeds": 1 }""", "recipes[0].ingredients")]
    [InlineData("""{ "name": "Pie", "feeds": 1, "ingredients": { "Dough": 0 } }""", "recipes[0].ingredients.Dough")]
    [InlineData("""{ "name": "Pie", "feeds": 1, "ingredients": { "Dough": "two" } }""", "recipes[0].ingredients.Dough")]
    [InlineData("""{ "name": "Pie", "feeds": 1, "ingredients": { "Dough": 1, "dough": 1 } }""", "recipes[0].ingredients.dough")]
    [InlineData("""{ "name": "Pie", "feeds": 1, "ingredients": { "Saffron": 1 } }""", "recipes[0].ingredients.Saffron")]
    public void Invalid_recipe_is_rejected_once_at_the_offending_field(string recipe, string field) =>
        Assert.Equal([field], ErrorFields(Recipes(recipe)));

    [Theory]
    [InlineData("""{ "ingredients": { "Dough": -1 } }""", "pantry.ingredients.Dough")]
    [InlineData("""{ "ingredients": { "Dough": 1, "DOUGH": 2 } }""", "pantry.ingredients.DOUGH")]
    [InlineData("""{ }""", "pantry.ingredients")]
    [InlineData("not json", "pantry")]
    public void Invalid_pantry_is_rejected(string pantry, string field) =>
        Assert.Equal([field], ErrorFields(Recipes(), pantry));

    [Fact]
    public void Duplicate_recipe_names_are_rejected_regardless_of_case()
    {
        var recipes = Recipes(
            """{ "name": "Pie", "feeds": 1, "ingredients": { "Dough": 1 } }""",
            """{ "name": "PIE", "feeds": 2, "ingredients": { "Dough": 2 } }""");

        Assert.Equal(["recipes[1].name"], ErrorFields(recipes));
    }

    [Fact]
    public void Every_error_is_reported_together()
    {
        var recipes = Recipes("""{ "name": "", "feeds": -1, "ingredients": {} }""");

        Assert.Equal(
            ["recipes[0].name", "recipes[0].feeds", "recipes[0].ingredients", "pantry.ingredients.Dough"],
            ErrorFields(recipes, """{ "ingredients": { "Dough": -1 } }"""));
    }

    [Fact]
    public void Recipe_may_use_an_ingredient_that_is_listed_but_out_of_stock()
    {
        var problem = SeedDataLoader.Parse(
            Recipes("""{ "name": "Pie", "feeds": 1, "ingredients": { "Meat": 2 } }"""), Pantry);

        Assert.Equal("Pie", Assert.Single(problem.Recipes).Name);
    }
}
