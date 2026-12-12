using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Infrastructure.Persistence.Repositories;

internal sealed class TaskRepository(TaskManagementDbContext context) : ITaskRepository
{
    // The global query filter hides soft-deleted tasks from every method here.
    public Task<TaskItem?> GetForUpdateAsync(int id, CancellationToken cancellationToken = default) =>
        context.Tasks.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public async Task<TaskReadModel?> GetReadModelAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await Project(context.Tasks.AsNoTracking().Where(t => t.Id == id))
            .FirstOrDefaultAsync(cancellationToken);
        return row?.ToReadModel();
    }

    public async Task AddAsync(TaskItem task, CancellationToken cancellationToken = default) =>
        await context.Tasks.AddAsync(task, cancellationToken);

    public async Task<TaskPage> QueryAsync(TaskQuery query, CancellationToken cancellationToken = default)
    {
        var tasks = context.Tasks.AsNoTracking();

        if (query.Status is { } status) tasks = tasks.Where(t => t.Status == status);
        if (query.Priority is { } priority) tasks = tasks.Where(t => t.Priority == priority);
        if (query.AssignedToUserId is { } assignee) tasks = tasks.Where(t => t.AssignedToUserId == assignee);
        if (query.ProjectType is { } projectType) tasks = tasks.Where(t => t.Project.ProjectType == projectType);

        var totalCount = await tasks.CountAsync(cancellationToken);

        var rows = await Project(Sort(tasks, query))
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new TaskPage(rows.Select(r => r.ToReadModel()).ToList(), totalCount);
    }

    // Priority is stored as tinyint Low=1..Critical=4 (ascending severity), so ordering by the column sorts by severity.
    private static IOrderedQueryable<TaskItem> Sort(IQueryable<TaskItem> tasks, TaskQuery q)
    {
        var desc = q.SortDirection == SortDirection.Desc;
        return q.SortBy switch
        {
            TaskSortField.Title => desc ? tasks.OrderByDescending(t => t.Title).ThenByDescending(t => t.Id)
                                        : tasks.OrderBy(t => t.Title).ThenBy(t => t.Id),
            TaskSortField.Priority => desc ? tasks.OrderByDescending(t => t.Priority).ThenByDescending(t => t.Id)
                                           : tasks.OrderBy(t => t.Priority).ThenBy(t => t.Id),
            _ => desc ? tasks.OrderByDescending(t => t.CreatedDate).ThenByDescending(t => t.Id)
                      : tasks.OrderBy(t => t.CreatedDate).ThenBy(t => t.Id),
        };
    }

    private static IQueryable<TaskRow> Project(IQueryable<TaskItem> tasks) =>
        tasks.Select(t => new TaskRow(
            t.Id, t.Title, t.Description, t.Status, t.Priority, t.Project.ProjectType,
            t.AssignedToUserId, t.AssignedTo.FullName, t.CreatedByUserId, t.CreatedBy.FullName,
            t.CreatedDate, t.ModifiedDate));
}
