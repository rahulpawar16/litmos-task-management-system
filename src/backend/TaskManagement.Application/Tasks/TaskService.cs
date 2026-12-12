using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Common;
using TaskManagement.Application.Common.Exceptions;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Tasks;

public sealed class TaskService(
    ITaskRepository tasks,
    IUserRepository users,
    ISummaryReader summaryReader,
    IDefaultProjectProvider defaultProject,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    private const string AssigneeMessage = "Assignee must be an active user.";

    public async Task<PagedResponse<TaskResponse>> ListAsync(TaskListRequest request, CancellationToken cancellationToken = default)
    {
        var query = TaskListQueryParser.Parse(request, currentUser.Id);
        var page = await tasks.QueryAsync(query, cancellationToken);
        var totalPages = (int)Math.Ceiling(page.TotalCount / (double)query.PageSize);
        return new PagedResponse<TaskResponse>(
            page.Items.Select(t => t.ToResponse(currentUser)).ToList(), query.Page, query.PageSize, page.TotalCount, totalPages);
    }

    public async Task<TaskResponse> GetAsync(int id, CancellationToken cancellationToken = default) =>
        (await tasks.GetReadModelAsync(id, cancellationToken) ?? throw TaskNotFound()).ToResponse(currentUser);

    public async Task<TaskResponse> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken = default)
    {
        var input = await ValidateAsync(request.Title, request.Description, request.Status, request.Priority, request.AssignedToUserId,
            currentAssigneeId: null, cancellationToken);

        var projectId = await defaultProject.GetDefaultProjectIdAsync(cancellationToken);
        var task = TaskItem.Create(
            projectId, input.Title, input.Description, input.Status, input.Priority, input.AssignedToUserId,
            currentUser.Id, Now());

        await tasks.AddAsync(task, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetAsync(task.Id, cancellationToken);
    }

    public async Task<TaskResponse> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken cancellationToken = default)
    {
        var task = await LoadEditableAsync(id, cancellationToken);
        var input = await ValidateAsync(request.Title, request.Description, request.Status, request.Priority, request.AssignedToUserId,
            task.AssignedToUserId, cancellationToken);

        task.Update(input.Title, input.Description, input.Status, input.Priority, input.AssignedToUserId, Now());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task<TaskResponse> UpdateStatusAsync(int id, UpdateTaskStatusRequest request, CancellationToken cancellationToken = default)
    {
        var task = await LoadEditableAsync(id, cancellationToken);
        if (request.Status is not { } status || !Enum.IsDefined(status))
        {
            throw new ValidationException("status", "Status is required and must be a valid value.");
        }

        task.ChangeStatus(status, Now());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var task = await tasks.GetForUpdateAsync(id, cancellationToken) ?? throw TaskNotFound();
        if (!TaskPermissions.CanDelete(currentUser, task.CreatedByUserId))
        {
            throw new ForbiddenException("Only the creator or an administrator can delete this task.");
        }

        task.SoftDelete(Now());
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public Task<TaskSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default) =>
        summaryReader.GetAsync(currentUser.Id, cancellationToken);

    private async Task<TaskItem> LoadEditableAsync(int id, CancellationToken cancellationToken)
    {
        var task = await tasks.GetForUpdateAsync(id, cancellationToken) ?? throw TaskNotFound();
        return TaskPermissions.CanEdit(currentUser, task.CreatedByUserId, task.AssignedToUserId)
            ? task
            : throw new ForbiddenException("Only the creator, the assignee or an administrator can modify this task.");
    }

    /// <summary>Shape rules for create/update; the assignee is looked up unless it equals <paramref name="currentAssigneeId"/> (unchanged).</summary>
    private async Task<ValidTaskInput> ValidateAsync(
        string? title,
        string? description,
        TaskItemStatus? status,
        TaskPriority? priority,
        int? assignedToUserId,
        int? currentAssigneeId,
        CancellationToken cancellationToken)
    {
        var errors = new ValidationErrors();

        var trimmedTitle = title?.Trim() ?? string.Empty;
        if (trimmedTitle.Length == 0)
        {
            errors.Add("title", "Title is required.");
        }
        else if (trimmedTitle.Length > TaskItem.TitleMaxLength)
        {
            errors.Add("title", $"Title must be at most {TaskItem.TitleMaxLength} characters.");
        }

        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (trimmedDescription is { Length: > TaskItem.DescriptionMaxLength })
        {
            errors.Add("description", $"Description must be at most {TaskItem.DescriptionMaxLength} characters.");
        }

        if (status is not { } validStatus || !Enum.IsDefined(validStatus))
        {
            errors.Add("status", "Status is required and must be a valid value.");
        }

        if (priority is not { } validPriority || !Enum.IsDefined(validPriority))
        {
            errors.Add("priority", "Priority is required and must be a valid value.");
        }

        if (assignedToUserId is not > 0)
        {
            errors.Add("assignedToUserId", "Assignee is required.");
        }
        else if (assignedToUserId != currentAssigneeId)
        {
            var assignee = await users.GetByIdAsync(assignedToUserId.Value, cancellationToken);
            if (assignee is not { IsActive: true })
            {
                errors.Add("assignedToUserId", AssigneeMessage);
            }
        }

        errors.ThrowIfAny();
        return new ValidTaskInput(trimmedTitle, trimmedDescription, status!.Value, priority!.Value, assignedToUserId!.Value);
    }

    private DateTime Now() => timeProvider.GetUtcNow().UtcDateTime;

    private static NotFoundException TaskNotFound() => new("Task not found.");

    private sealed record ValidTaskInput(string Title, string? Description, TaskItemStatus Status, TaskPriority Priority, int AssignedToUserId);
}
