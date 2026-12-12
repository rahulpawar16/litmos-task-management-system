using TaskManagement.Domain.Enums;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.Domain.Entities;

/// <summary>
/// A task (table <c>Tasks</c>). Named TaskItem to avoid clashing with System.Threading.Tasks.Task.
/// Tasks are never physically deleted: use <see cref="SoftDelete"/>. Business rules that need other aggregates
/// (assignee exists and is active, caller permissions) are enforced in the Application layer.
/// </summary>
public class TaskItem
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 4000;

    private TaskItem()
    {
    }

    public int Id { get; private set; }

    public int ProjectId { get; private set; }

    public string Title { get; private set; } = null!;

    public string? Description { get; private set; }

    public TaskItemStatus Status { get; private set; }

    public TaskPriority Priority { get; private set; }

    public int AssignedToUserId { get; private set; }

    public int CreatedByUserId { get; private set; }

    public DateTime CreatedDate { get; private set; }

    public DateTime ModifiedDate { get; private set; }

    public bool IsDeleted { get; private set; }

    public Project Project { get; private set; } = null!;

    public User AssignedTo { get; private set; } = null!;

    public User CreatedBy { get; private set; } = null!;

    public static TaskItem Create(
        int projectId,
        string title,
        string? description,
        TaskItemStatus status,
        TaskPriority priority,
        int assignedToUserId,
        int createdByUserId,
        DateTime nowUtc)
    {
        var task = new TaskItem
        {
            ProjectId = RequireId(projectId, "project"),
            AssignedToUserId = RequireId(assignedToUserId, "assigned user"),
            CreatedByUserId = RequireId(createdByUserId, "creator"),
            CreatedDate = nowUtc,
            ModifiedDate = nowUtc,
            IsDeleted = false,
        };
        task.Apply(title, description, status, priority);
        return task;
    }

    public void Update(
        string title,
        string? description,
        TaskItemStatus status,
        TaskPriority priority,
        int assignedToUserId,
        DateTime nowUtc)
    {
        EnsureNotDeleted();
        Apply(title, description, status, priority);
        AssignedToUserId = RequireId(assignedToUserId, "assigned user");
        ModifiedDate = nowUtc;
    }

    public void ChangeStatus(TaskItemStatus status, DateTime nowUtc)
    {
        EnsureNotDeleted();
        Status = RequireDefined(status, "status");
        ModifiedDate = nowUtc;
    }

    public void SoftDelete(DateTime nowUtc)
    {
        EnsureNotDeleted();
        IsDeleted = true;
        ModifiedDate = nowUtc;
    }

    private void Apply(string title, string? description, TaskItemStatus status, TaskPriority priority)
    {
        var trimmedTitle = (title ?? string.Empty).Trim();
        if (trimmedTitle.Length is 0 or > TitleMaxLength)
        {
            throw new DomainRuleException($"Title is required and must be at most {TitleMaxLength} characters.");
        }

        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (trimmedDescription is { Length: > DescriptionMaxLength })
        {
            throw new DomainRuleException($"Description must be at most {DescriptionMaxLength} characters.");
        }

        Title = trimmedTitle;
        Description = trimmedDescription;
        Status = RequireDefined(status, "status");
        Priority = RequireDefined(priority, "priority");
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new DomainRuleException("A deleted task cannot be modified.");
        }
    }

    private static int RequireId(int id, string what) =>
        id > 0 ? id : throw new DomainRuleException($"A valid {what} is required.");

    private static T RequireDefined<T>(T value, string what) where T : struct, Enum =>
        Enum.IsDefined(value) ? value : throw new DomainRuleException($"The {what} is not a valid value.");
}
