using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Abstractions;

/// <summary>An issued bearer token and its expiry (UTC).</summary>
public sealed record AccessToken(string Value, DateTime ExpiresAtUtc);

public interface ITokenService
{
    /// <summary>Issues a signed JWT (claims sub, email, name, role, jti, iat, exp) for the user.</summary>
    AccessToken Issue(User user);
}
