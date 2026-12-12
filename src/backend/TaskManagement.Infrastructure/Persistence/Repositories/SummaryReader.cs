using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Infrastructure.Persistence.Repositories;

/// <summary>
/// The only raw-SQL reader. Raw SQL bypasses EF query filters, so <c>IsDeleted = 0</c> is stated explicitly.
/// The user id is passed as a SQL parameter (interpolated FormattableString), never concatenated.
/// </summary>
internal sealed class SummaryReader(TaskManagementDbContext context) : ISummaryReader
{
    public async Task<TaskSummaryResponse> GetAsync(int currentUserId, CancellationToken cancellationToken = default)
    {
        var rows = await context.Database.SqlQuery<SummaryRow>($"""
            SELECT t.Status AS Status, t.Priority AS Priority, p.ProjectType AS ProjectType,
                   COUNT(*) AS Total,
                   SUM(CASE WHEN t.AssignedToUserId = {currentUserId} THEN 1 ELSE 0 END) AS Mine
            FROM Tasks t
            JOIN Projects p ON p.Id = t.ProjectId
            WHERE t.IsDeleted = 0 AND p.IsDeleted = 0
            GROUP BY t.Status, t.Priority, p.ProjectType
            """).ToListAsync(cancellationToken);

        int Count(Func<SummaryRow, bool> match) => rows.Where(match).Sum(r => r.Total);

        return new TaskSummaryResponse(
            rows.Sum(r => r.Total),
            new StatusCounts(
                Count(r => r.Status == (byte)TaskItemStatus.Backlog),
                Count(r => r.Status == (byte)TaskItemStatus.ToDo),
                Count(r => r.Status == (byte)TaskItemStatus.InProgress),
                Count(r => r.Status == (byte)TaskItemStatus.Done)),
            new PriorityCounts(
                Count(r => r.Priority == (byte)TaskPriority.Low),
                Count(r => r.Priority == (byte)TaskPriority.Medium),
                Count(r => r.Priority == (byte)TaskPriority.High),
                Count(r => r.Priority == (byte)TaskPriority.Critical)),
            new ProjectTypeCounts(
                Count(r => r.ProjectType == (byte)ProjectType.Billable),
                Count(r => r.ProjectType == (byte)ProjectType.NonBillable)),
            rows.Sum(r => r.Mine));
    }

    private sealed class SummaryRow
    {
        public byte Status { get; set; }

        public byte Priority { get; set; }

        public byte ProjectType { get; set; }

        public int Total { get; set; }

        public int Mine { get; set; }
    }
}
