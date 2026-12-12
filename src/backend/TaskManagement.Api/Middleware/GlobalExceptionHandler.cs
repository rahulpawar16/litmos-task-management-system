using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Application.Common.Exceptions;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.Api.Middleware;

/// <summary>Maps exceptions to RFC 7807 ProblemDetails with a stable <c>code</c> and the trace id (ADR-012).</summary>
public sealed class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            // Client went away; nothing to report and nobody to respond to.
            return true;
        }

        var (status, code, title) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "validation_failed", "Validation failed"),
            DomainRuleException => (StatusCodes.Status400BadRequest, "rule_violation", "Business rule violated"),
            InvalidCredentialsException => (StatusCodes.Status401Unauthorized, "invalid_credentials", "Invalid credentials"),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "unauthorized", "Unauthorized"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "forbidden", "Forbidden"),
            NotFoundException => (StatusCodes.Status404NotFound, "not_found", "Not found"),
            ConflictException => (StatusCodes.Status409Conflict, "conflict", "Conflict"),
            _ => (StatusCodes.Status500InternalServerError, "server_error", "An unexpected error occurred"),
        };

        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogInformation("Request rejected with {Status} {Code}", status, code);
        }

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            // Messages of expected (4xx) errors are safe to return; 5xx details are never exposed.
            Detail = status < StatusCodes.Status500InternalServerError ? exception.Message : null,
        };
        problem.Extensions["code"] = code;
        if (exception is ValidationException validation)
        {
            problem.Extensions["errors"] = validation.Errors;
        }

        ApiProblem.Decorate(httpContext, problem);
        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }
}
