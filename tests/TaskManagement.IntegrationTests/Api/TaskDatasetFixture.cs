using Microsoft.EntityFrameworkCore;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.IntegrationTests.Api;

/// <summary>
/// A known dataset written straight to the throw-away database (including a NonBillable project, which no endpoint can create).
/// Creation order = id order; <c>CreatedDate</c> order deliberately differs from title order.
///
///   Title    Status      Priority  Assignee  Creator  Project      Created(+min)  Deleted
///   Alpha    Backlog     Low       Alice     Alice    Billable     3
///   Bravo    ToDo        Medium    Bob       Alice    Billable     1
///   Charlie  InProgress  High      Alice     Bob      Billable     6
///   Delta    Done        Critical  Bob       Bob      Billable     0
///   Echo     ToDo        Critical  Alice     Alice    NonBillable  5
///   Foxtrot  Backlog     High      Bob       Alice    NonBillable  2
///   Golf     ToDo        Low       Alice     Bob      Billable     4              yes
///   Hotel    InProgress  Medium    Alice     Alice    Billable     7
/// </summary>
public sealed class TaskDatasetFixture : ApiFixture
{
    private static readonly DateTime Base = new(2026, 6, 1, 8, 0, 0, DateTimeKind.Utc);

    public Dictionary<string, int> Ids { get; } = [];

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        await using var db = CreateContext();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO Projects (Name, Description, ProjectType, IsDefault, IsDeleted, CreatedDate, ModifiedDate)
            VALUES (N'Non-billable test project', NULL, {(byte)ProjectType.NonBillable}, 0, 0, SYSUTCDATETIME(), SYSUTCDATETIME())
            """);
        var nonBillableId = (await db.Projects.SingleAsync(p => !p.IsDefault)).Id;

        var billable = DefaultProjectId;
        var rows = new (string Title, TaskItemStatus Status, TaskPriority Priority, SeededUser Assignee, SeededUser Creator, int Project, int Minute, bool Deleted)[]
        {
            ("Alpha", TaskItemStatus.Backlog, TaskPriority.Low, Alice, Alice, billable, 3, false),
            ("Bravo", TaskItemStatus.ToDo, TaskPriority.Medium, Bob, Alice, billable, 1, false),
            ("Charlie", TaskItemStatus.InProgress, TaskPriority.High, Alice, Bob, billable, 6, false),
            ("Delta", TaskItemStatus.Done, TaskPriority.Critical, Bob, Bob, billable, 0, false),
            ("Echo", TaskItemStatus.ToDo, TaskPriority.Critical, Alice, Alice, nonBillableId, 5, false),
            ("Foxtrot", TaskItemStatus.Backlog, TaskPriority.High, Bob, Alice, nonBillableId, 2, false),
            ("Golf", TaskItemStatus.ToDo, TaskPriority.Low, Alice, Bob, billable, 4, true),
            ("Hotel", TaskItemStatus.InProgress, TaskPriority.Medium, Alice, Alice, billable, 7, false),
        };

        foreach (var row in rows)
        {
            var created = Base.AddMinutes(row.Minute);
            var task = TaskItem.Create(row.Project, row.Title, null, row.Status, row.Priority, row.Assignee.Id, row.Creator.Id, created);
            db.Tasks.Add(task);
            await db.SaveChangesAsync();
            if (row.Deleted)
            {
                task.SoftDelete(created.AddMinutes(30));
                await db.SaveChangesAsync();
            }

            Ids[row.Title] = task.Id;
        }
    }
}
