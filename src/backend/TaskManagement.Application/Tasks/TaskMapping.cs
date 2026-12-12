using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Users;

namespace TaskManagement.Application.Tasks;

internal static class TaskMapping
{
    public static TaskResponse ToResponse(this TaskReadModel task, ICurrentUser caller) =>
        new(
            task.Id,
            task.Title,
            task.Description,
            task.Status,
            task.Priority,
            task.ProjectType,
            new UserLookupItem(task.AssignedToUserId, task.AssignedToFullName),
            new UserLookupItem(task.CreatedByUserId, task.CreatedByFullName),
            DateTime.SpecifyKind(task.CreatedDate, DateTimeKind.Utc),
            DateTime.SpecifyKind(task.ModifiedDate, DateTimeKind.Utc),
            new TaskPermissionsResponse(
                TaskPermissions.CanEdit(caller, task.CreatedByUserId, task.AssignedToUserId),
                TaskPermissions.CanDelete(caller, task.CreatedByUserId)));
}
