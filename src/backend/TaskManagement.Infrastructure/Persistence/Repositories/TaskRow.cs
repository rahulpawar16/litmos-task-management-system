using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Infrastructure.Persistence.Repositories;

/// <summary>
/// Query projection of a task. datetime2 values come back with <see cref="DateTimeKind.Unspecified"/>, so the
/// conversion to <see cref="TaskReadModel"/> stamps them as UTC (all stored times are UTC).
/// </summary>
internal sealed record TaskRow(
    int Id,
    string Title,
    string? Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    ProjectType ProjectType,
    int AssignedToUserId,
    string AssignedToFullName,
    int CreatedByUserId,
    string CreatedByFullName,
    DateTime CreatedDate,
    DateTime ModifiedDate)
{
    public TaskReadModel ToReadModel() => new(
        Id, Title, Description, Status, Priority, ProjectType,
        AssignedToUserId, AssignedToFullName, CreatedByUserId, CreatedByFullName,
        DateTime.SpecifyKind(CreatedDate, DateTimeKind.Utc),
        DateTime.SpecifyKind(ModifiedDate, DateTimeKind.Utc));
}
