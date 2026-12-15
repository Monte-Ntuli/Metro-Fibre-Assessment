using System.Text.Json.Serialization;
using RecipeOptimiser.Api;
using RecipeOptimiser.Api.Endpoints;
using RecipeOptimiser.Api.Errors;
using RecipeOptimiser.Domain.Seeding;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = 256 * 1024);

builder.Services.ConfigureHttpJsonOptions(json =>
{
    // Reject what would otherwise be quietly ignored or converted.
    json.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    json.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    json.SerializerOptions.AllowDuplicateProperties = false;
});

// Unreadable requests are thrown, so that they too are answered with problem details.
builder.Services.Configure<RouteHandlerOptions>(routes => routes.ThrowOnBadRequest = true);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
    .AllowAnyHeader()
    .AllowAnyMethod()));
builder.Services.AddOptions<OptimisationOptions>().BindConfiguration("Optimisation");

builder.Services.AddSingleton(services =>
{
    var directory = services.GetRequiredService<IConfiguration>()["SeedData:Directory"]
        ?? Path.Combine(AppContext.BaseDirectory, "data");

    return SeedDataLoader.Load(
        Path.Combine(directory, "recipes.json"), Path.Combine(directory, "pantry.json"));
});

var app = builder.Build();

// Load the seed data now, so that bad data stops the API from starting.
app.Services.GetRequiredService<RecipeOptimiser.Domain.MealProblem>();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.MapOpenApi();
app.UseSwaggerUI(ui => ui.SwaggerEndpoint("/openapi/v1.json", "Recipe Optimiser v1"));
app.MapApi();

app.Run();
