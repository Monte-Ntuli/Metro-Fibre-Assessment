using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using RecipeOptimiser.Api.Contracts;
using RecipeOptimiser.Api.Mapping;
using RecipeOptimiser.Domain;
using RecipeOptimiser.Domain.Feasibility;
using RecipeOptimiser.Solvers;
using RecipeOptimiser.Solvers.TieBreaks;

namespace RecipeOptimiser.Api.Endpoints;

internal static class ApiEndpoints
{
    public static void MapApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/v1").ProducesProblem(StatusCodes.Status500InternalServerError);

        api.MapGet("/recipes", (MealProblem seeded) =>
                TypedResults.Ok(seeded.Recipes.Select(r => r.ToDto()).ToArray()))
            .WithSummary("List the seeded recipes");

        api.MapGet("/pantry", (MealProblem seeded) => TypedResults.Ok(seeded.Pantry.ToResponse()))
            .WithSummary("Get the default pantry stock");

        api.MapGet("/solvers", () => TypedResults.Ok(new SolversResponse(
                [.. SolverCatalog.All.Select(s => new SolverDto(s.Name, s.IsExact))],
                [.. TieBreakRules.All.Select(r => r.Name)],
                SolverCatalog.DefaultName,
                TieBreakRules.DefaultName)))
            .WithSummary("List the solvers and tie-break rules");

        api.MapPost("/meal-plans/optimise", Optimise)
            .WithSummary("Find the plan that feeds the most people")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        api.MapPost("/meal-plans/for-people", ForPeople)
            .WithSummary("Find the plan that feeds an exact number of people")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        api.MapPost("/meal-plans/check", Check)
            .WithSummary("Check a plan built by hand")
            .ProducesValidationProblem();
    }

    private static Results<Ok<OptimiseResponse>, ProblemHttpResult> Optimise(
        OptimiseRequest request,
        MealProblem seeded,
        IOptions<OptimisationOptions> options,
        CancellationToken aborted)
    {
        var reader = new RequestReader();
        var solver = SolverCatalog.Find(request.Solver ?? SolverCatalog.DefaultName);
        var tieBreak = TieBreakRules.Find(request.TieBreak ?? TieBreakRules.DefaultName);

        if (solver is null)
        {
            reader.Add("solver", $"Choose one of: {string.Join(", ", SolverCatalog.All.Select(s => s.Name))}.");
        }

        if (tieBreak is null)
        {
            reader.Add("tieBreak", $"Choose one of: {string.Join(", ", TieBreakRules.All.Select(r => r.Name))}.");
        }

        var problem = reader.ReadProblem(request.Pantry, request.Recipes, seeded);
        reader.ThrowIfInvalid();

        var limit = options.Value.TimeLimit;
        using var timeout = new CancellationTokenSource(limit);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(aborted, timeout.Token);

        try
        {
            var outcome = MealPlanOptimiser.Optimise(problem, solver!, tieBreak!, either.Token);
            return TypedResults.Ok(outcome.ToResponse(solver!, tieBreak!));
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !aborted.IsCancellationRequested)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status422UnprocessableEntity,
                title: "The problem is too large to solve.",
                detail: $"Solving took longer than {limit.TotalSeconds:0.###} seconds. "
                    + "Try fewer recipes, less stock or another solver.");
        }
    }

    private static Results<Ok<TargetResponse>, ProblemHttpResult> ForPeople(
        TargetRequest request,
        MealProblem seeded,
        IOptions<OptimisationOptions> options,
        CancellationToken aborted)
    {
        var reader = new RequestReader();
        var tieBreak = TieBreakRules.Find(request.TieBreak ?? TieBreakRules.DefaultName);

        if (request.People is null or < 1)
        {
            reader.Add("people", "Expected a whole number of people, at least 1.");
        }
        else if (request.People > InputLimits.MaxNumber)
        {
            reader.Add("people", $"No more than {InputLimits.MaxNumber:N0} people are accepted.");
        }

        if (tieBreak is null)
        {
            reader.Add("tieBreak", $"Choose one of: {string.Join(", ", TieBreakRules.All.Select(r => r.Name))}.");
        }

        var problem = reader.ReadProblem(request.Pantry, request.Recipes, seeded);
        reader.ThrowIfInvalid();

        var limit = options.Value.TimeLimit;
        using var timeout = new CancellationTokenSource(limit);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(aborted, timeout.Token);

        try
        {
            var outcome = TargetPeopleFinder.Find(problem, request.People!.Value, tieBreak!, either.Token);
            return TypedResults.Ok(outcome.ToResponse(problem, tieBreak!));
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !aborted.IsCancellationRequested)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status422UnprocessableEntity,
                title: "The problem is too large to solve.",
                detail: $"Solving took longer than {limit.TotalSeconds:0.###} seconds. "
                    + "Try fewer recipes or less stock.");
        }
    }

    private static Ok<CheckResponse> Check(CheckRequest request, MealProblem seeded)
    {
        var reader = new RequestReader();
        var problem = reader.ReadProblem(request.Pantry, request.Recipes, seeded);
        var plan = reader.ReadPlan(request.Counts);

        return TypedResults.Ok(PlanEvaluator.Evaluate(problem, plan).ToResponse());
    }
}
