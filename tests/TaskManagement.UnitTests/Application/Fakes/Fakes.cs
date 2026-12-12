using System.Reflection;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Tasks;
using TaskManagement.Application.Users;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.UnitTests.Application.Fakes;

internal static class EntityIds
{
    public static T WithId<T>(this T entity, int id) where T : class
    {
        typeof(T).GetProperty("Id", BindingFlags.Public | BindingFlags.Instance)!.SetValue(entity, id);
        return entity;
    }
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public static readonly DateTimeOffset Default = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => now;
}

internal sealed class FakeCurrentUser(int id, UserRole role = UserRole.User) : ICurrentUser
{
    public int Id { get; } = id;

    public UserRole Role { get; } = role;

    public bool IsAdmin => Role == UserRole.Admin;
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.CompletedTask;
    }
}

internal sealed class FakeDefaultProjectProvider(int projectId = 42) : IDefaultProjectProvider
{
    public int Calls { get; private set; }

    public Task<int> GetDefaultProjectIdAsync(CancellationToken cancellationToken = default)
    {
        Calls++;
        return Task.FromResult(projectId);
    }
}

internal sealed class FakeSummaryReader : ISummaryReader
{
    public int? LastUserId { get; private set; }

    public Task<TaskSummaryResponse> GetAsync(int currentUserId, CancellationToken cancellationToken = default)
    {
        LastUserId = currentUserId;
        return Task.FromResult(new TaskSummaryResponse(0, new StatusCounts(0, 0, 0, 0), new PriorityCounts(0, 0, 0, 0), new ProjectTypeCounts(0, 0), 0));
    }
}

internal sealed class FakePasswordHasher : IPasswordHasher
{
    public int HashCalls { get; private set; }

    public string Hash(string password)
    {
        HashCalls++;
        return "hashed:" + password;
    }

    public bool Verify(string passwordHash, string password) => passwordHash == "hashed:" + password;
}

internal sealed class FakeTokenService : ITokenService
{
    public AccessToken Issue(User user) => new("token-for-" + user.Id, new DateTime(2026, 1, 15, 11, 0, 0, DateTimeKind.Unspecified));
}

internal sealed class FakeUserRepository : IUserRepository
{
    private readonly List<User> _users = [];
    private int _nextId = 1;

    public IReadOnlyList<User> Users => _users;

    public User Seed(string name, string email, bool active = true, UserRole role = UserRole.User, string password = "Passw0rd1")
    {
        var now = FixedTimeProvider.Default.UtcDateTime;
        var user = role == UserRole.Admin
            ? User.CreateAdmin(name, email, "hashed:" + password, now)
            : User.Create(name, email, "hashed:" + password, now);
        if (!active)
        {
            user.Deactivate();
        }

        user.WithId(_nextId++);
        _users.Add(user);
        return user;
    }

    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.FirstOrDefault(u => u.Id == id));

    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.FirstOrDefault(u => u.Email == normalizedEmail));

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.Any(u => u.Email == normalizedEmail));

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        user.WithId(_nextId++);
        _users.Add(user);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<UserLookupItem>> ListActiveLookupAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<UserLookupItem>>(_users.Where(u => u.IsActive).Select(u => new UserLookupItem(u.Id, u.FullName)).ToList());
}

internal sealed class FakeTaskRepository(FakeUserRepository users) : ITaskRepository
{
    private readonly List<TaskItem> _tasks = [];
    private int _nextId = 100;

    public IReadOnlyList<TaskItem> Tasks => _tasks;

    public TaskQuery? LastQuery { get; private set; }

    public TaskItem Seed(int createdBy, int assignedTo, bool deleted = false, int projectId = 42)
    {
        var task = TaskItem.Create(projectId, "Seed", null, TaskItemStatus.ToDo, TaskPriority.Medium, assignedTo, createdBy, FixedTimeProvider.Default.UtcDateTime.AddDays(-1));
        task.WithId(_nextId++);
        if (deleted)
        {
            task.SoftDelete(FixedTimeProvider.Default.UtcDateTime.AddHours(-1));
        }

        _tasks.Add(task);
        return task;
    }

    public Task<TaskItem?> GetForUpdateAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_tasks.FirstOrDefault(t => t.Id == id && !t.IsDeleted));

    public async Task<TaskReadModel?> GetReadModelAsync(int id, CancellationToken cancellationToken = default)
    {
        var task = _tasks.FirstOrDefault(t => t.Id == id && !t.IsDeleted);
        if (task is null)
        {
            return null;
        }

        var assignee = await users.GetByIdAsync(task.AssignedToUserId, cancellationToken);
        var creator = await users.GetByIdAsync(task.CreatedByUserId, cancellationToken);
        return new TaskReadModel(
            task.Id, task.Title, task.Description, task.Status, task.Priority, ProjectType.Billable,
            task.AssignedToUserId, assignee?.FullName ?? "?", task.CreatedByUserId, creator?.FullName ?? "?",
            task.CreatedDate, task.ModifiedDate);
    }

    public Task AddAsync(TaskItem task, CancellationToken cancellationToken = default)
    {
        task.WithId(_nextId++);
        _tasks.Add(task);
        return Task.CompletedTask;
    }

    public Task<TaskPage> QueryAsync(TaskQuery query, CancellationToken cancellationToken = default)
    {
        LastQuery = query;
        return Task.FromResult(new TaskPage([], 45));
    }
}
