using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Tasks;

/// <summary>Validated list query. Filters are AND-combined; null means "no filter". Page is 1-based, PageSize 1-100.</summary>
public sealed record TaskQuery(
    TaskItemStatus? Status,
    TaskPriority? Priority,
    int? AssignedToUserId,
    ProjectType? ProjectType,
    TaskSortField SortBy,
    SortDirection SortDirection,
    int Page,
    int PageSize);
