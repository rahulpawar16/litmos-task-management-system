namespace TaskManagement.Domain.Enums;

/// <summary>
/// Application roles. Numeric values are a STABLE CONTRACT (tinyint column); never renumber, only append.
/// Clients can never choose a role; Admin exists only via seeding/bootstrap. Zero is intentionally unused.
/// </summary>
public enum UserRole : byte
{
    User = 1,
    Admin = 2,
}
