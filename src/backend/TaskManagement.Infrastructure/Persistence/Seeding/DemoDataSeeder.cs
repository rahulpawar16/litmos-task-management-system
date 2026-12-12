using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TaskManagement.Application.Abstractions;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Infrastructure.Persistence.Seeding;

/// <summary>A demo account created by the seeder together with its generated password (shown/written once).</summary>
public sealed record GeneratedCredential(string Email, string Role, string Password);

/// <summary>
/// DEVELOPMENT-ONLY sample data: 3 users, then 12 live tasks (+1 soft-deleted) that all reference the default
/// project. Requires <see cref="ReferenceDataSeeder"/> to have run. Idempotent: users are matched by email and
/// tasks are only inserted when the Tasks table is empty. No real credentials are ever seeded.
/// </summary>
public sealed class DemoDataSeeder(
    TaskManagementDbContext db,
    IOptions<DemoSeedOptions> options,
    IPasswordHasher passwordHasher,
    IDefaultProjectProvider defaultProject,
    TimeProvider clock,
    ILogger<DemoDataSeeder> logger)
{
    private const string Domain = "taskmanagement.test"; // reserved .test TLD: never a real mailbox
    private const string PasswordAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";

    private static readonly (string FullName, string Local, bool Admin)[] DemoUsers =
    [
        ("Demo Admin", "admin", true),
        ("Alice Anderson", "alice", false),
        ("Bob Brown", "bob", false),
    ];

    /// <summary>Returns credentials only for users created by THIS run and only when passwords were generated.</summary>
    public async Task<IReadOnlyList<GeneratedCredential>> SeedAsync(CancellationToken cancellationToken = default)
    {
        var projectId = await defaultProject.GetDefaultProjectIdAsync(cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        var shared = options.Value.DemoUserPassword;
        var generated = new List<GeneratedCredential>();

        foreach (var (fullName, local, admin) in DemoUsers)
        {
            var email = $"{local}@{Domain}";
            if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
            {
                continue;
            }

            var password = string.IsNullOrWhiteSpace(shared) ? GeneratePassword() : shared;
            var hash = passwordHasher.Hash(password);
            db.Users.Add(admin
                ? User.CreateAdmin(fullName, email, hash, now)
                : User.Create(fullName, email, hash, now));

            if (string.IsNullOrWhiteSpace(shared))
            {
                generated.Add(new GeneratedCredential(email, admin ? nameof(UserRole.Admin) : nameof(UserRole.User), password));
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        if (await db.Tasks.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            logger.LogInformation("Tasks already exist; demo tasks not seeded.");
            return generated;
        }

        var ids = await db.Users
            .Where(u => u.Email == $"admin@{Domain}" || u.Email == $"alice@{Domain}" || u.Email == $"bob@{Domain}")
            .ToDictionaryAsync(u => u.Email, u => u.Id, cancellationToken);
        int admin_ = ids[$"admin@{Domain}"], alice = ids[$"alice@{Domain}"], bob = ids[$"bob@{Domain}"];

        // (title, description, status, priority, assignee, creator, ageInDays, softDeleted)
        var rows = new (string Title, string? Description, TaskItemStatus Status, TaskPriority Priority, int Assignee, int Creator, int Age, bool Deleted)[]
        {
            ("Set up CI pipeline", "Build, test and lint on every pull request.", TaskItemStatus.Done, TaskPriority.High, admin_, admin_, 28, false),
            ("Design database schema", "Users, Projects, Tasks with soft delete.", TaskItemStatus.Done, TaskPriority.Critical, alice, admin_, 24, false),
            ("Implement login endpoint", "JWT issuance with generic failure message.", TaskItemStatus.InProgress, TaskPriority.High, alice, admin_, 12, false),
            ("Build dashboard summary", "Counts by status, priority and classification.", TaskItemStatus.InProgress, TaskPriority.Medium, bob, alice, 9, false),
            ("Write onboarding form", "Simple additional-user form for admins.", TaskItemStatus.ToDo, TaskPriority.Medium, bob, admin_, 7, false),
            ("Add task filtering", "Filter by status, priority, assignee, type.", TaskItemStatus.ToDo, TaskPriority.High, alice, bob, 6, false),
            ("Review security checklist", null, TaskItemStatus.ToDo, TaskPriority.Critical, admin_, admin_, 5, false),
            ("Prepare demo data", "Sample users and tasks for development.", TaskItemStatus.Done, TaskPriority.Low, bob, bob, 4, false),
            ("Investigate slow list query", "Check plans after seeding 10k rows.", TaskItemStatus.Backlog, TaskPriority.Medium, alice, alice, 3, false),
            ("Draft user guide", null, TaskItemStatus.Backlog, TaskPriority.Low, bob, admin_, 2, false),
            ("Refine error messages", "Make validation text friendlier.", TaskItemStatus.Backlog, TaskPriority.Low, admin_, alice, 1, false),
            ("Evaluate caching options", "Not needed at current scale.", TaskItemStatus.InProgress, TaskPriority.Low, alice, bob, 1, false),
            ("Obsolete spike (soft-deleted sample)", "Demonstrates that deleted tasks are excluded.", TaskItemStatus.ToDo, TaskPriority.Medium, bob, admin_, 20, true),
        };

        foreach (var r in rows)
        {
            var created = now.AddDays(-r.Age);
            var task = TaskItem.Create(projectId, r.Title, r.Description, r.Status, r.Priority, r.Assignee, r.Creator, created);
            if (r.Deleted)
            {
                task.SoftDelete(created.AddDays(1));
            }

            db.Tasks.Add(task);
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded {Count} demo tasks (including one soft-deleted).", rows.Length);
        return generated;
    }

    private static string GeneratePassword()
    {
        // 20 chars from an unambiguous alphabet, plus guaranteed upper/lower/digit to satisfy the password policy.
        Span<char> chars = stackalloc char[20];
        for (var i = 0; i < chars.Length; i++)
        {
            chars[i] = PasswordAlphabet[RandomNumberGenerator.GetInt32(PasswordAlphabet.Length)];
        }

        chars[0] = "ABCDEFGHJKLMNPQRSTUVWXYZ"[RandomNumberGenerator.GetInt32(24)];
        chars[1] = "abcdefghijkmnopqrstuvwxyz"[RandomNumberGenerator.GetInt32(25)];
        chars[2] = "23456789"[RandomNumberGenerator.GetInt32(8)];
        return new string(chars);
    }
}
