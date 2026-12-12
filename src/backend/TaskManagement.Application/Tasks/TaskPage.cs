namespace TaskManagement.Application.Tasks;

/// <summary>One page of read models plus the total number of matching tasks (before paging).</summary>
public sealed record TaskPage(IReadOnlyList<TaskReadModel> Items, int TotalCount);
