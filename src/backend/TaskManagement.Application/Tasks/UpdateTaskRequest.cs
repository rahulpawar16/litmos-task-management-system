using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Tasks;

public sealed record UpdateTaskRequest(
    string? Title,
    string? Description,
    TaskItemStatus? Status,
    TaskPriority? Priority,
    int? AssignedToUserId);
