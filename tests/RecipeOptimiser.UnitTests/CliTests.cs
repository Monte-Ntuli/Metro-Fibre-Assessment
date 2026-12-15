using RecipeOptimiser.Cli;

namespace RecipeOptimiser.UnitTests;

public sealed class CliTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory().FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var code = CliApp.Run(args, output, error);

        return (code, output.ToString(), error.ToString());
    }

    private string File(string name, string content)
    {
        var path = Path.Combine(_directory, name);
        System.IO.File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public void Solves_the_seeded_problem_by_default()
    {
        var (code, output, error) = Run();

        Assert.Equal(CliApp.Success, code);
        Assert.Empty(error);
        Assert.Contains("This plan feeds 12 people, the most possible", output);
        Assert.Contains("Solved by branch-and-bound", output);
        Assert.Contains("Tie-break: fewest-leftovers", output);
    }

    [Fact]
    public void Lists_all_optimal_plans_preferred_first()
    {
        var (code, output, _) = Run("--tie-break", "most-variety", "--all");

        Assert.Equal(CliApp.Success, code);
        Assert.Contains("All 5 optimal plans, preferred first:", output);
        Assert.Contains("  1. 1 × Burger, 1 × Pie, 1 × Sandwich, 1 × Pasta, 1 × Salad, 1 × Pizza (3 units left over)", output);
        Assert.Contains("  5. ", output);
    }

    [Fact]
    public void Without_all_only_the_recommended_plan_is_shown() =>
        Assert.DoesNotContain("optimal plans", Run().Output);

    [Theory]
    [InlineData("exhaustive")]
    [InlineData("dynamic-programming")]
    [InlineData("BRANCH-AND-BOUND")]
    public void Every_exact_solver_gives_the_same_answer(string solver) =>
        Assert.Contains("feeds 12 people", Run("--solver", solver).Output);

    [Fact]
    public void A_heuristic_is_not_called_the_best_and_has_no_list_of_plans()
    {
        var (code, output, _) = Run("--solver=greedy-biggest-dish", "--all");

        Assert.Equal(CliApp.Success, code);
        Assert.Contains("feeds 11 people", output);
        Assert.DoesNotContain("most possible", output);
        Assert.Contains("is not exact", output);
    }

    [Fact]
    public void Reads_a_pantry_and_recipes_from_files()
    {
        var pantry = File("pantry.json", """{ "ingredients": { "Flour": 10 } }""");
        var recipes = File(
            "recipes.json",
            """{ "recipes": [ { "name": "Bread", "feeds": 3, "ingredients": { "Flour": 5 } } ] }""");

        var (code, output, _) = Run("--pantry", pantry, "--recipes", recipes);

        Assert.Equal(CliApp.Success, code);
        Assert.Contains("feeds 6 people", output);
        Assert.Contains("2 × Bread", output);
    }

    [Fact]
    public void A_smaller_pantry_changes_the_answer()
    {
        var pantry = File(
            "pantry.json",
            """{ "ingredients": { "Cucumber": 2, "Olives": 0, "Lettuce": 0, "Meat": 0, "Tomato": 0, "Cheese": 0, "Dough": 2 } }""");

        Assert.Contains("feeds 2 people", Run("--pantry", pantry).Output);
    }

    [Fact]
    public void Shows_help_and_exits_cleanly()
    {
        var (code, output, error) = Run("--help");

        Assert.Equal(CliApp.Success, code);
        Assert.Empty(error);
        Assert.Contains("Usage: optimise", output);
        Assert.Contains("branch-and-bound, dynamic-programming, exhaustive", output);
        Assert.Contains("fewest-leftovers, most-variety, fewest-dishes", output);
    }

    [Theory]
    [InlineData("--solver magic", "Unknown solver 'magic'. Choose one of: branch-and-bound")]
    [InlineData("--tie-break coin-toss", "Unknown tie-break rule 'coin-toss'. Choose one of: fewest-leftovers")]
    [InlineData("--colour red", "Unknown option '--colour'.")]
    [InlineData("pantry.json", "Unknown option 'pantry.json'.")]
    [InlineData("--pantry", "--pantry needs a value.")]
    [InlineData("--solver --all", "--solver needs a value.")]
    [InlineData("--solver exhaustive --solver exhaustive", "--solver was given more than once.")]
    [InlineData("--time-limit soon", "--time-limit must be a number of seconds above zero")]
    [InlineData("--time-limit 0", "--time-limit must be a number of seconds above zero")]
    [InlineData("--time-limit -3", "--time-limit must be a number of seconds above zero")]
    public void Mistakes_in_the_command_line_are_explained(string command, string message)
    {
        var (code, output, error) = Run(command.Split(' '));

        Assert.Equal(CliApp.UsageError, code);
        Assert.Empty(output);
        Assert.Contains(message, error);
        Assert.Contains("optimise --help", error);
    }

    [Fact]
    public void Every_mistake_is_reported_at_once()
    {
        var (_, _, error) = Run("--solver", "magic", "--tie-break", "coin-toss");

        Assert.Contains("Unknown solver", error);
        Assert.Contains("Unknown tie-break", error);
    }

    [Fact]
    public void A_missing_file_is_reported_without_a_stack_trace()
    {
        var (code, output, error) = Run("--pantry", Path.Combine(_directory, "nothing.json"));

        Assert.Equal(CliApp.Failure, code);
        Assert.Empty(output);
        Assert.StartsWith("Cannot read the input:", error);
        Assert.DoesNotContain(" at ", error);
    }

    [Fact]
    public void An_invalid_pantry_lists_every_problem_by_field()
    {
        var pantry = File(
            "pantry.json",
            """{ "ingredients": { "Dough": -1, "Meat": 1, "meat": 2 } }""");

        var (code, _, error) = Run("--pantry", pantry);

        Assert.Equal(CliApp.Failure, code);
        Assert.Contains("pantry.ingredients.Dough: The quantity cannot be negative.", error);
        Assert.Contains("pantry.ingredients.meat: The ingredient is listed more than once.", error);
    }

    [Fact]
    public void Stops_when_the_time_limit_passes()
    {
        // Four independent recipes with 100 units each: about 100 million combinations to try.
        var recipes = File(
            "recipes.json",
            """
            { "recipes": [
              { "name": "A", "feeds": 1, "ingredients": { "I1": 1 } },
              { "name": "B", "feeds": 1, "ingredients": { "I2": 1 } },
              { "name": "C", "feeds": 1, "ingredients": { "I3": 1 } },
              { "name": "D", "feeds": 1, "ingredients": { "I4": 1 } } ] }
            """);
        var pantry = File("pantry.json", """{ "ingredients": { "I1": 100, "I2": 100, "I3": 100, "I4": 100 } }""");

        var (code, output, error) = Run(
            "--pantry", pantry, "--recipes", recipes, "--solver", "exhaustive", "--time-limit", "0.05");

        Assert.Equal(CliApp.Failure, code);
        Assert.Empty(output);
        Assert.Contains("Stopped: solving took longer than", error);
    }

    [Fact]
    public void Stops_when_the_user_cancels()
    {
        var error = new StringWriter();

        var code = CliApp.Run([], new StringWriter(), error, new CancellationToken(canceled: true));

        Assert.Equal(CliApp.Cancelled, code);
        Assert.Equal("Cancelled.", error.ToString().Trim());
    }

    [Fact]
    public void Reports_a_problem_too_large_for_the_solver()
    {
        const string recipe = """{ "name": "NAME", "feeds": 1, "ingredients": { "Flour": 1 } }""";
        var recipes = File(
            "recipes.json",
            $$"""{ "recipes": [ {{recipe.Replace("NAME", "A")}}, {{recipe.Replace("NAME", "B")}} ] }""");
        var pantry = File("pantry.json", """{ "ingredients": { "Flour": 5000 } }""");

        var (code, _, error) = Run("--pantry", pantry, "--recipes", recipes);

        Assert.Equal(CliApp.Failure, code);
        Assert.Contains("too large for branch-and-bound", error);
    }
}
