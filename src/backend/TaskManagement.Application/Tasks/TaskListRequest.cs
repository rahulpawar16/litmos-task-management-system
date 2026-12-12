namespace TaskManagement.Application.Tasks;

/// <summary>Raw query-string values of GET /api/tasks; parsed and validated by <see cref="TaskService"/> (400 on bad values).</summary>
public sealed record TaskListRequest(
    string? Status,
    string? Priority,
    int? AssignedToUserId,
    bool? AssignedToMe,
    string? ProjectType,
    string? SortBy,
    string? SortDir,
    int? Page,
    int? PageSize);
