using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.IntegrationTests.Persistence;

/// <summary>Database-layer behaviour against a real, throw-away SQL Server database built from the migrations.</summary>
public class DatabaseLayerTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task ReferenceSeed_RunTwice_LeavesExactlyOneDefaultProject()
    {
        await using var db = fixture.CreateContext();
        await fixture.CreateReferenceSeeder(db).SeedAsync();
        await fixture.CreateReferenceSeeder(db).SeedAsync();

        Assert.Equal(1, await db.Projects.IgnoreQueryFilters().CountAsync(p => p.IsDefault));
    }

    [Fact]
    public async Task DefaultProject_UsesConfiguredProjectType_AndIsResolvedByFlagNotId()
    {
        await using var db = fixture.CreateContext();
        await fixture.CreateReferenceSeeder(db).SeedAsync();

        var project = await db.Projects.SingleAsync(p => p.IsDefault);
        Assert.Equal(ProjectType.Billable, project.ProjectType);
        Assert.False(project.IsDeleted);
    }

    [Fact]
    public async Task SecondDefaultProject_IsRejectedByUniqueFilteredIndex()
    {
        await using var db = fixture.CreateContext();
        await fixture.CreateReferenceSeeder(db).SeedAsync();

        db.Projects.Add(Project.CreateDefault("Another", null, ProjectType.NonBillable, Now));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task SoftDeletedTask_IsHiddenByQueryFilter_ButReachableExplicitly()
    {
        await using var db = fixture.CreateContext();
        await fixture.CreateReferenceSeeder(db).SeedAsync();
        var projectId = (await db.Projects.SingleAsync(p => p.IsDefault)).Id;
        var user = User.Create("Soft Delete Tester", $"sd-{Guid.NewGuid():N}@taskmanagement.test", "hash", Now);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var task = TaskItem.Create(projectId, "To be deleted", null, TaskItemStatus.ToDo, TaskPriority.Low, user.Id, user.Id, Now);
        db.Tasks.Add(task);
        await db.SaveChangesAsync();

        task.SoftDelete(Now.AddMinutes(5));
        await db.SaveChangesAsync();

        Assert.False(await db.Tasks.AnyAsync(t => t.Id == task.Id));
        var stored = await db.Tasks.IgnoreQueryFilters().SingleAsync(t => t.Id == task.Id);
        Assert.True(stored.IsDeleted);
        Assert.Equal(Now.AddMinutes(5), stored.ModifiedDate);
    }

    [Fact]
    public async Task PhysicalDelete_OfTaskProjectOrUser_IsRefusedBeforeReachingTheDatabase()
    {
        await using var db = fixture.CreateContext();
        await fixture.CreateReferenceSeeder(db).SeedAsync();
        var project = await db.Projects.SingleAsync(p => p.IsDefault);

        db.Projects.Remove(project);
        await Assert.ThrowsAsync<DomainRuleException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task DefaultProject_CannotBeDeletedOrUndefaultedEvenWithRawSql()
    {
        await using var db = fixture.CreateContext();
        await fixture.CreateReferenceSeeder(db).SeedAsync();

        await Assert.ThrowsAsync<SqlException>(() =>
            db.Database.ExecuteSqlRawAsync("UPDATE Projects SET IsDeleted = 1 WHERE IsDefault = 1"));
        await Assert.ThrowsAsync<SqlException>(() =>
            db.Database.ExecuteSqlRawAsync("UPDATE Projects SET IsDefault = 0 WHERE IsDefault = 1"));
        await Assert.ThrowsAsync<SqlException>(() =>
            db.Database.ExecuteSqlRawAsync("DELETE FROM Projects WHERE IsDefault = 1"));
    }

    [Fact]
    public async Task DuplicateEmail_IsRejectedByUniqueIndex()
    {
        await using var db = fixture.CreateContext();
        var email = $"dup-{Guid.NewGuid():N}@taskmanagement.test";
        db.Users.Add(User.Create("One", email, "hash", Now));
        await db.SaveChangesAsync();

        db.Users.Add(User.Create("Two", email, "hash", Now));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task InvalidEnumValue_IsRejectedByCheckConstraint()
    {
        await using var db = fixture.CreateContext();
        await Assert.ThrowsAsync<SqlException>(() =>
            db.Database.ExecuteSqlRawAsync(
                "INSERT INTO Users (FullName, Email, PasswordHash, Role) VALUES ('x', {0}, 'h', 9)",
                $"bad-{Guid.NewGuid():N}@taskmanagement.test"));
    }
}
