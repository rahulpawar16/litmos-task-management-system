namespace TaskManagement.Application.Tasks;

public sealed record TaskSummaryResponse(
    int TotalActive,
    StatusCounts ByStatus,
    PriorityCounts ByPriority,
    ProjectTypeCounts ByProjectType,
    int AssignedToMe);
