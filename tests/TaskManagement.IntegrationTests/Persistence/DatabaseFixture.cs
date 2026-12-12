using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TaskManagement.Domain.Enums;
using TaskManagement.Infrastructure.Persistence;
using TaskManagement.Infrastructure.Persistence.Seeding;
using TaskManagement.Infrastructure.Security;

namespace TaskManagement.IntegrationTests.Persistence;

/// <summary>
/// Creates a throw-away SQL Server database (TaskManagement_Test_&lt;guid&gt;) on the local development instance
/// via the real migrations, and drops it afterwards. Never touches the development database.
/// </summary>
public sealed class DatabaseFixture : Xunit.IAsyncLifetime
{
    private const string Server = @".\SQLEXPRESS2022";
    private readonly string _name = $"TaskManagement_Test_{Guid.NewGuid():N}";

    public string ConnectionString =>
        $"Server={Server};Database={_name};Integrated Security=true;TrustServerCertificate=true;";

    public TaskManagementDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<TaskManagementDbContext>().UseSqlServer(ConnectionString).Options);

    public ReferenceDataSeeder CreateReferenceSeeder(TaskManagementDbContext db, ProjectType type = ProjectType.Billable) =>
        new(
            db,
            Options.Create(new DefaultProjectOptions { ProjectType = type }),
            Options.Create(new BootstrapAdminOptions()),
            new PasswordHasher(),
            TimeProvider.System,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<ReferenceDataSeeder>.Instance);

    public async Task InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync();
    }
}
