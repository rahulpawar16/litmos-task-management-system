namespace TaskManagement.Domain.Enums;

/// <summary>Application roles. Clients can never choose a role; Admin exists only via seeding.</summary>
public enum UserRole
{
    User,
    Admin,
}
