using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Users;

public sealed record UserResponse(int Id, string FullName, string Email, UserRole Role, bool IsActive, DateTime CreatedDate);
