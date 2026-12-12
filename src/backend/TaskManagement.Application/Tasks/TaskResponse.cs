using TaskManagement.Application.Users;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Tasks;

public sealed record TaskResponse(
    int Id,
    string Title,
    string? Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    ProjectType ProjectType,
    UserLookupItem AssignedTo,
    UserLookupItem CreatedBy,
    DateTime CreatedDate,
    DateTime ModifiedDate,
    TaskPermissionsResponse Permissions);
