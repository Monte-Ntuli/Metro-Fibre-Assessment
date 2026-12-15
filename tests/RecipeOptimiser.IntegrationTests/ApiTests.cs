using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace RecipeOptimiser.IntegrationTests;

public class ApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Optimise = "/api/v1/meal-plans/optimise";
    private const string Check = "/api/v1/meal-plans/check";
    private const string ForPeople = "/api/v1/meal-plans/for-people";
    private const string Pantry =
        """{"Cucumber":2,"Olives":2,"Lettuce":3,"Meat":6,"Tomato":6,"Cheese":8,"Dough":10}""";

    private readonly HttpClient _client = factory.CreateClient();

    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private Task<HttpResponseMessage> Post(string url, string body) =>
        _client.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/json"));

    private static async Task<JsonElement> Problem(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await Json(response);
        Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("title").GetString()));
        return problem;
    }

    private static string[] ErrorFields(JsonElement problem) =>
        problem.GetProperty("errors").EnumerateObject().Select(e => e.Name).ToArray();

    [Fact]
    public async Task Lists_the_seeded_recipes()
    {
        var recipes = await _client.GetFromJsonAsync<JsonElement>("/api/v1/recipes");

        Assert.Equal(6, recipes.GetArrayLength());
        Assert.Equal("Burger", recipes[0].GetProperty("name").GetString());
        Assert.Equal(1, recipes[0].GetProperty("ingredients").GetProperty("Dough").GetInt32());
    }

    [Fact]
    public async Task Returns_the_default_pantry()
    {
        var body = await _client.GetFromJsonAsync<JsonElement>("/api/v1/pantry");

        Assert.Equal(10, body.GetProperty("pantry").GetProperty("Dough").GetInt32());
    }

    [Fact]
    public async Task Lists_solvers_and_tie_break_rules()
    {
        var body = await _client.GetFromJsonAsync<JsonElement>("/api/v1/solvers");

        Assert.Equal(5, body.GetProperty("solvers").GetArrayLength());
        Assert.Equal(3, body.GetProperty("tieBreakRules").GetArrayLength());
        Assert.Equal("branch-and-bound", body.GetProperty("defaultSolver").GetString());
    }

    [Theory]
    [InlineData("branch-and-bound")]
    [InlineData("dynamic-programming")]
    [InlineData("exhaustive")]
    public async Task Optimises_with_each_exact_solver(string solver)
    {
        var response = await Post(Optimise, $$"""{"pantry":{{Pantry}},"solver":"{{solver}}"}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await Json(response);
        Assert.Equal(12, body.GetProperty("peopleFed").GetInt32());
        Assert.True(body.GetProperty("isOptimal").GetBoolean());
        Assert.Equal(5, body.GetProperty("optimalPlans").GetArrayLength());
        Assert.Equal("fewest-leftovers", body.GetProperty("tieBreak").GetString());
        Assert.Equal(2, body.GetProperty("optimalPlans")[0].GetProperty("counts").GetProperty("Pie").GetInt32());
        Assert.Equal(4, body.GetProperty("bindingIngredients").GetArrayLength());
        Assert.Contains("12 people", body.GetProperty("explanation").GetString());
        Assert.True(body.GetProperty("solveTimeMilliseconds").GetDouble() >= 0);
    }

    [Fact]
    public async Task A_heuristic_result_is_not_called_optimal()
    {
        var body = await Json(await Post(Optimise, $$"""{"pantry":{{Pantry}},"solver":"greedy-biggest-dish"}"""));

        Assert.Equal(11, body.GetProperty("peopleFed").GetInt32());
        Assert.False(body.GetProperty("isOptimal").GetBoolean());
        Assert.Empty(body.GetProperty("optimalPlans").EnumerateArray());
        Assert.Empty(body.GetProperty("extraUnitGains").EnumerateArray());
    }

    [Fact]
    public async Task Optimises_recipes_sent_with_the_request()
    {
        var body = await Json(await Post(
            Optimise,
            """{"pantry":{"Flour":10},"recipes":[{"name":"Bread","feeds":3,"ingredients":{"Flour":5}}]}"""));

        Assert.Equal(6, body.GetProperty("peopleFed").GetInt32());
    }

    [Theory]
    [InlineData("""{"pantry":{}}""", "pantry.Dough")]
    [InlineData("""{}""", "pantry")]
    [InlineData("""{"pantry":{"Flour":-1},"recipes":[]}""", "pantry.Flour")]
    [InlineData("""{"pantry":{"Flour":1000001},"recipes":[]}""", "pantry.Flour")]
    [InlineData("""{"pantry":{"Flour":1.5},"recipes":[]}""", "pantry.Flour")]
    [InlineData("""{"pantry":{"Flour":"5"},"recipes":[]}""", "pantry.Flour")]
    [InlineData("""{"pantry":{"Flour":1},"recipes":[{"name":"Bread","ingredients":{"Flour":1}}]}""", "recipes[0].feeds")]
    [InlineData("""{"pantry":{"Flour":1},"recipes":[{"name":"Bread","feeds":1,"ingredients":{"Egg":1}}]}""", "recipes[0].ingredients.Egg")]
    [InlineData("""{"pantry":{"Flour":1},"recipes":[null]}""", "recipes[0]")]
    [InlineData("""{"pantry":{"Flour":1},"recipes":[],"solver":"magic"}""", "solver")]
    [InlineData("""{"pantry":{"Flour":1},"recipes":[],"tieBreak":"coin-toss"}""", "tieBreak")]
    public async Task Invalid_input_names_the_field(string request, string field)
    {
        var problem = await Problem(await Post(Optimise, request), HttpStatusCode.BadRequest);

        Assert.Contains(field, ErrorFields(problem));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("""{"pantry":{"Flour":1},"tiebreakk":"x"}""")]
    public async Task Unreadable_requests_get_problem_details(string request) =>
        await Problem(await Post(Optimise, request), HttpStatusCode.BadRequest);

    [Fact]
    public async Task Wrong_content_type_gets_problem_details() =>
        await Problem(
            await _client.PostAsync(Optimise, new StringContent("pantry", Encoding.UTF8, "text/plain")),
            HttpStatusCode.UnsupportedMediaType);

    [Fact]
    public async Task Unknown_path_gets_problem_details() =>
        await Problem(await _client.GetAsync("/api/v1/nothing"), HttpStatusCode.NotFound);

    [Fact]
    public async Task Too_many_tied_plans_is_unprocessable()
    {
        const string recipe = """{"name":"NAME","feeds":1,"ingredients":{"Flour":1}}""";
        var request = $$"""
            {"pantry":{"Flour":5000},"recipes":[{{recipe.Replace("NAME", "A")}},{{recipe.Replace("NAME", "B")}}]}
            """;

        await Problem(await Post(Optimise, request), HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Running_out_of_time_is_unprocessable()
    {
        using var hurried = factory.WithWebHostBuilder(b => b.UseSetting("Optimisation:TimeLimit", "00:00:00"));
        var response = await hurried.CreateClient().PostAsync(
            Optimise, new StringContent($$"""{"pantry":{{Pantry}}}""", Encoding.UTF8, "application/json"));

        await Problem(response, HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Checks_a_feasible_plan()
    {
        var response = await Post(Check, $$$"""{"pantry":{{{Pantry}}},"counts":{"Pizza":2,"Pasta":1,"Sandwich":2}}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await Json(response);
        Assert.True(body.GetProperty("isFeasible").GetBoolean());
        Assert.Equal(12, body.GetProperty("peopleFed").GetInt32());
        Assert.Empty(body.GetProperty("shortages").EnumerateArray());
    }

    [Fact]
    public async Task An_infeasible_plan_is_a_result_listing_the_shortages()
    {
        var response = await Post(Check, $$$"""{"pantry":{{{Pantry}}},"counts":{"Pizza":3}}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await Json(response);
        Assert.False(body.GetProperty("isFeasible").GetBoolean());
        Assert.Equal(2, body.GetProperty("shortages").GetArrayLength());
    }

    [Theory]
    [InlineData("""{"Soup":1}""", "counts.Soup")]
    [InlineData("""{"Pie":-1}""", "counts.Pie")]
    [InlineData("null", "counts")]
    public async Task Invalid_counts_name_the_field(string counts, string field)
    {
        var problem = await Problem(
            await Post(Check, $$"""{"pantry":{{Pantry}},"counts":{{counts}}}"""), HttpStatusCode.BadRequest);

        Assert.Equal([field], ErrorFields(problem).ToList());
    }

    [Fact]
    public async Task Allows_the_Angular_development_server()
    {
        var request = new HttpRequestMessage(HttpMethod.Options, Optimise);
        request.Headers.Add("Origin", "http://localhost:4200");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        var response = await _client.SendAsync(request);

        Assert.Equal(
            "http://localhost:4200",
            Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Theory]
    [InlineData("/swagger/index.html")]
    [InlineData("/openapi/v1.json")]
    public async Task Serves_the_API_documentation(string url) =>
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync(url)).StatusCode);

    [Fact]
    public async Task Finds_a_plan_for_an_exact_number_of_people()
    {
        var body = await Json(await Post(ForPeople, $$"""{"people":7,"pantry":{{Pantry}}}"""));

        Assert.True(body.GetProperty("isExactMatch").GetBoolean());
        Assert.Equal(7, body.GetProperty("peopleFed").GetInt64());
        Assert.Equal(12, body.GetProperty("maxPeopleFed").GetInt64());
        Assert.Equal(7, body.GetProperty("bestPlan").GetProperty("dishes").EnumerateArray()
            .Sum(d => d.GetProperty("peopleFed").GetInt64()));
        Assert.Contains("exactly 7 people", body.GetProperty("explanation").GetString());
    }

    [Fact]
    public async Task Offers_the_best_it_can_when_the_target_is_too_high()
    {
        var body = await Json(await Post(ForPeople, $$"""{"people":50,"pantry":{{Pantry}}}"""));

        Assert.False(body.GetProperty("isExactMatch").GetBoolean());
        Assert.Equal(12, body.GetProperty("peopleFed").GetInt64());
        Assert.Equal(4, body.GetProperty("otherPlans").GetArrayLength());
    }

    [Fact]
    public async Task Applies_the_tie_break_to_a_target_plan()
    {
        var fewest = await Json(await Post(ForPeople, $$"""{"people":12,"pantry":{{Pantry}},"tieBreak":"fewest-dishes"}"""));
        var variety = await Json(await Post(ForPeople, $$"""{"people":12,"pantry":{{Pantry}},"tieBreak":"most-variety"}"""));

        Assert.Equal("fewest-dishes", fewest.GetProperty("tieBreak").GetString());
        Assert.NotEqual(
            fewest.GetProperty("bestPlan").GetProperty("dishes").GetRawText(),
            variety.GetProperty("bestPlan").GetProperty("dishes").GetRawText());
    }

    [Theory]
    [InlineData("""{"pantry":{"Flour":1},"recipes":[]}""", "people")]
    [InlineData("""{"people":0,"pantry":{"Flour":1},"recipes":[]}""", "people")]
    [InlineData("""{"people":-4,"pantry":{"Flour":1},"recipes":[]}""", "people")]
    [InlineData("""{"people":1000001,"pantry":{"Flour":1},"recipes":[]}""", "people")]
    [InlineData("""{"people":2,"recipes":[]}""", "pantry")]
    [InlineData("""{"people":2,"pantry":{"Flour":1},"recipes":[],"tieBreak":"coin-toss"}""", "tieBreak")]
    public async Task A_target_request_names_the_invalid_field(string request, string field)
    {
        var problem = await Problem(await Post(ForPeople, request), HttpStatusCode.BadRequest);

        Assert.Contains(field, ErrorFields(problem));
    }

    [Fact]
    public async Task A_target_with_too_many_tied_plans_is_unprocessable()
    {
        var request = """{"people":999,"pantry":{"Flour":1000},"recipes":[{"name":"A","feeds":1,"ingredients":{"Flour":1}},{"name":"B","feeds":1,"ingredients":{"Flour":1}}]}""";

        await Problem(await Post(ForPeople, request), HttpStatusCode.UnprocessableEntity);
    }
}
