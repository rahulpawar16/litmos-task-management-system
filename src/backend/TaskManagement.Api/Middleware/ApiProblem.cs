using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace TaskManagement.Api.Middleware;

/// <summary>Shared ProblemDetails conventions of the API contract: <c>type</c>, <c>code</c> and <c>traceId</c>.</summary>
internal static class ApiProblem
{
    public static string CodeFor(int status) => status switch
    {
        StatusCodes.Status400BadRequest => "validation_failed",
        StatusCodes.Status401Unauthorized => "unauthorized",
        StatusCodes.Status403Forbidden => "forbidden",
        StatusCodes.Status404NotFound => "not_found",
        StatusCodes.Status409Conflict => "conflict",
        StatusCodes.Status429TooManyRequests => "rate_limited",
        _ => "server_error",
    };

    /// <summary>Fills type, traceId and (when absent) code. Safe to call more than once.</summary>
    public static void Decorate(HttpContext httpContext, ProblemDetails problem)
    {
        var status = problem.Status ?? httpContext.Response.StatusCode;
        problem.Status = status;
        problem.Type = $"https://httpstatuses.io/{status}";
        problem.Extensions.TryAdd("code", CodeFor(status));
        problem.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;
    }

    public static ProblemDetails Validation(HttpContext httpContext, IDictionary<string, string[]> errors)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation failed",
            Detail = "One or more fields are invalid.",
        };
        problem.Extensions["code"] = "validation_failed";
        problem.Extensions["errors"] = errors;
        Decorate(httpContext, problem);
        return problem;
    }
}
