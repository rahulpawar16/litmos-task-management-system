using TaskManagement.Domain.Enums;

namespace TaskManagement.Application.Tasks;

/// <summary>Flat read projection of a task (no entities leave Infrastructure for reads). Dates are UTC.</summary>
public sealed record TaskReadModel(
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
    DateTime ModifiedDate);
