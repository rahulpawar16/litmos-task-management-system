using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Abstractions;

public interface ITaskRepository
{
    /// <summary>Loads a TRACKED, non-deleted task for modification (null when missing or soft-deleted).</summary>
    Task<TaskItem?> GetForUpdateAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Read-only projection of a non-deleted task incl. names and project type; null when missing/deleted.</summary>
    Task<TaskReadModel?> GetReadModelAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Stages the task for insertion; persisted by <see cref="IUnitOfWork"/>. The Id is set after save.</summary>
    Task AddAsync(TaskItem task, CancellationToken cancellationToken = default);

    /// <summary>
    /// Filters (AND), sorts and pages IN THE DATABASE over non-deleted tasks. Sort by <see cref="TaskQuery.SortBy"/>/
    /// <see cref="TaskQuery.SortDirection"/> (priority by severity), then Id (same direction) as tie-break.
    /// Skip = (Page - 1) * PageSize. TotalCount is the count before paging.
    /// </summary>
    Task<TaskPage> QueryAsync(TaskQuery query, CancellationToken cancellationToken = default);
}
