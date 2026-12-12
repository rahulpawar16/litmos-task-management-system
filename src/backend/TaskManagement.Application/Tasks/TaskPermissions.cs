using TaskManagement.Application.Abstractions;

namespace TaskManagement.Application.Tasks;

/// <summary>Resource-based task rules (User-Roles-and-Permissions.md): pure functions, the single source of truth.</summary>
public static class TaskPermissions
{
    /// <summary>Edit and status change: creator, assignee or Admin.</summary>
    public static bool CanEdit(ICurrentUser caller, int createdByUserId, int assignedToUserId) =>
        caller.IsAdmin || caller.Id == createdByUserId || caller.Id == assignedToUserId;

    /// <summary>Delete: creator or Admin.</summary>
    public static bool CanDelete(ICurrentUser caller, int createdByUserId) =>
        caller.IsAdmin || caller.Id == createdByUserId;
}
