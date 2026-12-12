using TaskManagement.Domain.Enums;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.Domain.Entities;

/// <summary>
/// An account. Users are never deleted: deactivate with <see cref="Deactivate"/> so historical task
/// assignments and authorship are preserved.
/// </summary>
public class User
{
    public const int FullNameMaxLength = 100;
    public const int EmailMaxLength = 256;
    public const int PasswordHashMaxLength = 512;

    private User()
    {
    }

    public int Id { get; private set; }

    public string FullName { get; private set; } = null!;

    /// <summary>Stored trimmed and lower-cased; unique.</summary>
    public string Email { get; private set; } = null!;

    public string PasswordHash { get; private set; } = null!;

    public UserRole Role { get; private set; }

    public bool IsActive { get; private set; }

    public DateTime CreatedDate { get; private set; }

    public ICollection<TaskItem> AssignedTasks { get; } = [];

    public ICollection<TaskItem> CreatedTasks { get; } = [];

    /// <summary>Creates a standard user (role <see cref="UserRole.User"/>, active). The only path available to clients.</summary>
    public static User Create(string fullName, string email, string passwordHash, DateTime nowUtc) =>
        Build(fullName, email, passwordHash, UserRole.User, nowUtc);

    /// <summary>Creates an administrator. Reserved for seeding/bootstrap; never exposed to client input.</summary>
    public static User CreateAdmin(string fullName, string email, string passwordHash, DateTime nowUtc) =>
        Build(fullName, email, passwordHash, UserRole.Admin, nowUtc);

    public static string NormalizeEmail(string email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;

    private static User Build(string fullName, string email, string passwordHash, UserRole role, DateTime nowUtc)
    {
        var name = (fullName ?? string.Empty).Trim();
        if (name.Length is 0 or > FullNameMaxLength)
        {
            throw new DomainRuleException($"Full name is required and must be at most {FullNameMaxLength} characters.");
        }

        var normalizedEmail = NormalizeEmail(email);
        if (normalizedEmail.Length is 0 or > EmailMaxLength || !normalizedEmail.Contains('@'))
        {
            throw new DomainRuleException($"A valid email of at most {EmailMaxLength} characters is required.");
        }

        if (string.IsNullOrWhiteSpace(passwordHash) || passwordHash.Length > PasswordHashMaxLength)
        {
            throw new DomainRuleException("A password hash is required.");
        }

        return new User
        {
            FullName = name,
            Email = normalizedEmail,
            PasswordHash = passwordHash,
            Role = role,
            IsActive = true,
            CreatedDate = nowUtc,
        };
    }
}
