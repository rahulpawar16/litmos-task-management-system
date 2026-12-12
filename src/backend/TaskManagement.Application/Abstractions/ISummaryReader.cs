using TaskManagement.Application.Tasks;

namespace TaskManagement.Application.Abstractions;

public interface ISummaryReader
{
    /// <summary>
    /// Counts of non-deleted tasks via one parameterised raw-SQL round trip. All buckets are always populated
    /// (zeros included); <c>AssignedToMe</c> counts tasks assigned to <paramref name="currentUserId"/>.
    /// </summary>
    Task<TaskSummaryResponse> GetAsync(int currentUserId, CancellationToken cancellationToken = default);
}
