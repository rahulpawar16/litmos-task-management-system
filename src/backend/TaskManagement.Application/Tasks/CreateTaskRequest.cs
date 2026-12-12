using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Tasks;

/// <summary>Nullable members so a missing field produces a field-level validation error. No project/creator/role fields exist by design.</summary>
public sealed record CreateTaskRequest(
    string? Title,
    string? Description,
    TaskItemStatus? Status,
    TaskPriority? Priority,
    int? AssignedToUserId);
