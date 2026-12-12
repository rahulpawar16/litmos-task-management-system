using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Abstractions;

/// <summary>The authenticated caller, derived from the validated JWT. Only valid inside an authorized request.</summary>
public interface ICurrentUser
{
    int Id { get; }

    UserRole Role { get; }

    bool IsAdmin { get; }
}
