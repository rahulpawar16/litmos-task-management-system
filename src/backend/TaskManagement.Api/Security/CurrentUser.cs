using TaskManagement.Application.Abstractions;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Api.Security;

/// <summary>Reads the caller's id and role from the validated JWT claims (<c>sub</c>, <c>role</c>).</summary>
public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public int Id =>
        int.TryParse(accessor.HttpContext?.User.FindFirst(JwtClaims.Subject)?.Value, out var id)
            ? id
            : throw new InvalidOperationException("No authenticated user in the current request.");

    public UserRole Role =>
        Enum.TryParse<UserRole>(accessor.HttpContext?.User.FindFirst(JwtClaims.Role)?.Value, out var role) && Enum.IsDefined(role)
            ? role
            : throw new InvalidOperationException("The authenticated user has no valid role claim.");

    public bool IsAdmin => Role == UserRole.Admin;
}
