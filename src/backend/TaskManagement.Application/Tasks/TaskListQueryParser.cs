using TaskManagement.Application.Common;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Tasks;

/// <summary>Turns raw list parameters into a <see cref="TaskQuery"/>; invalid values are reported, never ignored or clamped.</summary>
internal static class TaskListQueryParser
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public static TaskQuery Parse(TaskListRequest request, int currentUserId)
    {
        var errors = new ValidationErrors();

        var status = ParseEnum<TaskItemStatus>(request.Status, "status", errors);
        var priority = ParseEnum<TaskPriority>(request.Priority, "priority", errors);
        var projectType = ParseEnum<ProjectType>(request.ProjectType, "projectType", errors);
        var sortBy = ParseEnum<TaskSortField>(request.SortBy, "sortBy", errors) ?? TaskSortField.CreatedDate;
        var sortDir = ParseEnum<SortDirection>(request.SortDir, "sortDir", errors) ?? SortDirection.Desc;

        int? assignee = request.AssignedToUserId;
        if (request.AssignedToMe == true)
        {
            if (assignee is not null)
            {
                errors.Add("assignedToMe", "assignedToMe cannot be combined with assignedToUserId.");
            }

            assignee = currentUserId;
        }

        if (assignee is <= 0)
        {
            errors.Add("assignedToUserId", "assignedToUserId must be a positive integer.");
        }

        var page = request.Page ?? 1;
        if (page < 1)
        {
            errors.Add("page", "page must be 1 or greater.");
        }

        var pageSize = request.PageSize ?? DefaultPageSize;
        if (pageSize is < 1 or > MaxPageSize)
        {
            errors.Add("pageSize", $"pageSize must be between 1 and {MaxPageSize}.");
        }

        errors.ThrowIfAny();
        return new TaskQuery(status, priority, assignee, projectType, sortBy, sortDir, page, pageSize);
    }

    /// <summary>Case-insensitive member-name parsing; numeric values are rejected.</summary>
    public static T? ParseEnum<T>(string? value, string field, ValidationErrors errors) where T : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim();
        if (text.All(char.IsLetter) && Enum.TryParse<T>(text, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed))
        {
            return parsed;
        }

        errors.Add(field, $"'{text}' is not a valid {field}. Allowed: {string.Join(", ", Enum.GetNames<T>())}.");
        return null;
    }
}
