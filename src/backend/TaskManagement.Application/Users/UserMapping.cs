using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Users;

internal static class UserMapping
{
    public static UserResponse ToResponse(this User user) =>
        new(user.Id, user.FullName, user.Email, user.Role, user.IsActive, DateTime.SpecifyKind(user.CreatedDate, DateTimeKind.Utc));
}
