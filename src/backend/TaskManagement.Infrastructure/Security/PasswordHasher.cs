using Microsoft.AspNetCore.Identity;
using TaskManagement.Application.Abstractions;

namespace TaskManagement.Infrastructure.Security;

/// <summary>
/// Adapter over ASP.NET Core Identity's <see cref="PasswordHasher{TUser}"/> (PBKDF2, random salt, versioned
/// format). Only the hashing primitive is used; no Identity user store or framework is involved (ADR-014).
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private static readonly object NoUser = new();
    private readonly PasswordHasher<object> _inner = new();

    public string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        return _inner.HashPassword(NoUser, password);
    }

    public bool Verify(string passwordHash, string password)
    {
        if (string.IsNullOrEmpty(passwordHash) || string.IsNullOrEmpty(password))
        {
            return false;
        }

        var result = _inner.VerifyHashedPassword(NoUser, passwordHash, password);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
