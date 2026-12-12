using Microsoft.AspNetCore.Authentication.JwtBearer;
using TaskManagement.Application.Abstractions;

namespace TaskManagement.Api.Security;

/// <summary>Rejects otherwise valid tokens whose user is missing or deactivated, so deactivation applies immediately.</summary>
internal static class ActiveUserTokenValidator
{
    public static async Task ValidateAsync(TokenValidatedContext context)
    {
        var subject = context.Principal?.FindFirst(JwtClaims.Subject)?.Value;
        if (!int.TryParse(subject, out var userId))
        {
            context.Fail("Token has no valid subject.");
            return;
        }

        var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
        var user = await users.GetByIdAsync(userId, context.HttpContext.RequestAborted);
        if (user is not { IsActive: true })
        {
            context.Fail("User is missing or inactive.");
        }
    }
}
