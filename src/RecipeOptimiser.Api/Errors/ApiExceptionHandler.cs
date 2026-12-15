using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using RecipeOptimiser.Domain.Validation;
using RecipeOptimiser.Solvers;

namespace RecipeOptimiser.Api.Errors;

/// <summary>
/// Turns expected failures into RFC 9457 problem details. Anything else is left to the framework,
/// which answers with a 500 that gives nothing away.
/// </summary>
internal sealed class ApiExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        IResult? result = exception switch
        {
            DomainValidationException invalid => TypedResults.ValidationProblem(
                invalid.Errors
                    .GroupBy(e => e.Field)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray())),

            BadHttpRequestException { InnerException: JsonException json } =>
                TypedResults.ValidationProblem(new Dictionary<string, string[]>
                {
                    [FieldOf(json)] = ["The value could not be read. Check the JSON, its type and the field's spelling."],
                }),

            BadHttpRequestException bad => TypedResults.Problem(
                statusCode: bad.StatusCode, detail: "The request could not be read."),

            SolverLimitExceededException limit => TypedResults.Problem(
                statusCode: StatusCodes.Status422UnprocessableEntity,
                title: "The problem is too large to solve.",
                detail: limit.Message),

            _ => null,
        };

        if (result is null)
        {
            return false;
        }

        await result.ExecuteAsync(httpContext);
        return true;
    }

    private static string FieldOf(JsonException exception)
    {
        var path = exception.Path?.TrimStart('$').TrimStart('.');
        return string.IsNullOrEmpty(path) ? "body" : path;
    }
}
