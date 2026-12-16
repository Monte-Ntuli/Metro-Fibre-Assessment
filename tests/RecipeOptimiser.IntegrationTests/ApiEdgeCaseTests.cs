using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace RecipeOptimiser.IntegrationTests;

/// <summary>Unusual and extreme requests, and agreement between the endpoints.</summary>
public class ApiEdgeCaseTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Optimise = "/api/v1/meal-plans/optimise";
    private const string Check = "/api/v1/meal-plans/check";
    private const string ForPeople = "/api/v1/meal-plans/for-people";
    private const string Pantry =
        """{"Cucumber":2,"Olives":2,"Lettuce":3,"Meat":6,"Tomato":6,"Cheese":8,"Dough":10}""";

    private readonly HttpClient _client = factory.CreateClient();

    private Task<HttpResponseMessage> Post(string url, string body) =>
        _client.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/json"));

    private async Task<JsonElement> Ok(string url, string body)
    {
        var response = await Post(url, body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<string[]> ErrorFields(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        return problem.TryGetProperty("errors", out var errors)
            ? [.. errors.EnumerateObject().Select(e => e.Name)]
            : [];
    }

    private static string Recipes(int count) => "[" + string.Join(
        ",", Enumerable.Range(0, count).Select(i => $$$"""{"name":"R{{{i}}}","feeds":1,"ingredients":{"Flour":1}}""")) + "]";

    [Fact]
    public async Task An_empty_pantry_feeds_nobody()
    {
        var body = await Ok(Optimise, """{"pantry":{"Cucumber":0,"Olives":0,"Lettuce":0,"Meat":0,"Tomato":0,"Cheese":0,"Dough":0}}""");

        Assert.Equal(0, body.GetProperty("peopleFed").GetInt64());
        Assert.Equal(0, body.GetProperty("bestPlan").GetProperty("dishes").GetArrayLength());
    }

    [Fact]
    public async Task No_recipes_feed_nobody()
    {
        var body = await Ok(Optimise, """{"pantry":{"Flour":5},"recipes":[]}""");

        Assert.Equal(0, body.GetProperty("peopleFed").GetInt64());
    }

    [Fact]
    public async Task Huge_stock_does_not_overflow()
    {
        var body = await Ok(
            Optimise,
            """{"pantry":{"Flour":1000000},"recipes":[{"name":"Bread","feeds":1000000,"ingredients":{"Flour":1}}]}""");

        Assert.Equal(1_000_000_000_000, body.GetProperty("peopleFed").GetInt64());
    }

    [Fact]
    public async Task Names_are_matched_without_regard_to_letter_case()
    {
        var body = await Ok(
            Optimise,
            """{"pantry":{"FLOUR":4},"recipes":[{"name":"Bread","feeds":2,"ingredients":{"flour":2}}]}""");

        Assert.Equal(4, body.GetProperty("peopleFed").GetInt64());
    }

    [Fact]
    public async Task A_missing_pantry_ingredient_is_blamed_on_the_pantry()
    {
        var fields = await ErrorFields(await Post(Optimise, """{"pantry":{"Dough":10}}"""), HttpStatusCode.BadRequest);

        Assert.Contains(fields, f => f.StartsWith("pantry."));
    }

    [Theory]
    [InlineData(31, 1, "recipes")]
    [InlineData(1, 31, "pantry")]
    public async Task Requests_over_the_size_limits_are_refused(int recipes, int ingredients, string field)
    {
        var pantry = "{" + string.Join(",", Enumerable.Range(0, ingredients).Select(i => $"\"Flour{i}\":1")) + "}";
        var recipeList = recipes == 1
            ? """[{"name":"A","feeds":1,"ingredients":{"Flour0":1}}]"""
            : Recipes(recipes).Replace("Flour", "Flour0");

        var fields = await ErrorFields(
            await Post(Optimise, $$"""{"pantry":{{pantry}},"recipes":{{recipeList}}}"""),
            HttpStatusCode.BadRequest);

        Assert.Contains(field, fields);
    }

    [Theory]
    [InlineData("""{"pantry":{"Flour":1000001},"recipes":[]}""")]
    [InlineData("""{"pantry":{"Flour":1},"recipes":[{"name":"A","feeds":1000001,"ingredients":{"Flour":1}}]}""")]
    [InlineData("""{"pantry":{"Flour":-1},"recipes":[]}""")]
    [InlineData("""{"pantry":{"Flour":1},"recipes":[{"name":"A","feeds":0,"ingredients":{"Flour":1}}]}""")]
    [InlineData("""{"pantry":{"Flour":1},"recipes":[{"name":"A","feeds":1,"ingredients":{"Flour":0}}]}""")]
    [InlineData("""{"pantry":{"Flour":1.5},"recipes":[]}""")]
    public async Task Out_of_range_numbers_are_refused(string request) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(Optimise, request)).StatusCode);

    [Fact]
    public async Task Duplicate_recipe_names_are_refused()
    {
        var request = """{"pantry":{"Flour":1},"recipes":[{"name":"A","feeds":1,"ingredients":{"Flour":1}},{"name":"a","feeds":2,"ingredients":{"Flour":1}}]}""";

        Assert.Equal(HttpStatusCode.BadRequest, (await Post(Optimise, request)).StatusCode);
    }

    [Fact]
    public async Task A_body_over_the_size_limit_is_not_accepted()
    {
        using var content = new StringContent(
            $$"""{"pantry":{"Flour":1},"recipes":[],"note":"{{new string('x', 300 * 1024)}}"}""",
            Encoding.UTF8,
            "application/json");

        var response = await _client.PostAsync(Optimise, content);

        Assert.True(response.StatusCode is HttpStatusCode.RequestEntityTooLarge or HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Refuses_an_origin_that_is_not_allowed()
    {
        var request = new HttpRequestMessage(HttpMethod.Options, Optimise);
        request.Headers.Add("Origin", "http://evil.example");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        var response = await _client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Running_out_of_time_feeding_a_set_number_is_unprocessable()
    {
        using var hurried = factory.WithWebHostBuilder(b => b.UseSetting("Optimisation:TimeLimit", "00:00:00"));

        var response = await hurried.CreateClient().PostAsync(
            ForPeople,
            new StringContent($$"""{"people":5,"pantry":{{Pantry}}}""", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Describes_every_endpoint_in_the_OpenAPI_document()
    {
        var document = await _client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        var operations = document.GetProperty("paths").EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject().Select(method => $"{method.Name.ToUpperInvariant()} {path.Name}"))
            .ToArray();

        Assert.Contains("POST /api/v1/meal-plans/for-people", operations);
        Assert.Equal(6, operations.Length);
    }

    [Theory]
    [InlineData("fewest-leftovers")]
    [InlineData("most-variety")]
    [InlineData("fewest-dishes")]
    public async Task Every_optimal_plan_is_confirmed_by_the_check_endpoint(string tieBreak)
    {
        var optimised = await Ok(Optimise, $$"""{"pantry":{{Pantry}},"tieBreak":"{{tieBreak}}"}""");
        var best = optimised.GetProperty("peopleFed").GetInt64();

        foreach (var plan in optimised.GetProperty("optimalPlans").EnumerateArray())
        {
            var checkedPlan = await Ok(
                Check, $$"""{"pantry":{{Pantry}},"counts":{{plan.GetProperty("counts").GetRawText()}}}""");

            Assert.True(checkedPlan.GetProperty("isFeasible").GetBoolean());
            Assert.Equal(best, checkedPlan.GetProperty("peopleFed").GetInt64());
        }
    }

    [Fact]
    public async Task Feeding_the_maximum_gives_the_same_recommendation_as_optimising()
    {
        var optimised = await Ok(Optimise, $$"""{"pantry":{{Pantry}}}""");
        var targeted = await Ok(ForPeople, $$"""{"people":12,"pantry":{{Pantry}}}""");

        Assert.Equal(
            optimised.GetProperty("bestPlan").GetProperty("dishes").GetRawText(),
            targeted.GetProperty("bestPlan").GetProperty("dishes").GetRawText());
        Assert.Equal(
            optimised.GetProperty("optimalPlans").GetArrayLength() - 1,
            targeted.GetProperty("otherPlans").GetArrayLength());
    }

    [Fact]
    public async Task Every_total_up_to_the_maximum_is_either_met_exactly_or_reported_as_closest()
    {
        for (var people = 1; people <= 14; people++)
        {
            var body = await Ok(ForPeople, $$"""{"people":{{people}},"pantry":{{Pantry}}}""");

            var fed = body.GetProperty("peopleFed").GetInt64();
            Assert.Equal(fed == people, body.GetProperty("isExactMatch").GetBoolean());
            Assert.True(fed <= 12);
            Assert.Equal(
                fed,
                body.GetProperty("bestPlan").GetProperty("dishes").EnumerateArray().Sum(d => d.GetProperty("peopleFed").GetInt64()));
        }
    }

    [Fact]
    public async Task Handles_many_requests_at_once()
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 40).Select(i =>
            i % 2 == 0
                ? Post(Optimise, $$"""{"pantry":{{Pantry}}}""")
                : Post(ForPeople, $$"""{"people":{{i % 12 + 1}},"pantry":{{Pantry}}}""")));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
    }
}
