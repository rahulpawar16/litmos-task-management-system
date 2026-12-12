using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace TaskManagement.Infrastructure.Persistence.Seeding;

/// <summary>Explicit database commands behind <c>--migrate</c> and <c>--seed</c>. Never runs at normal application start.</summary>
public sealed class DatabaseInitializer(
    TaskManagementDbContext db,
    ReferenceDataSeeder referenceSeeder,
    DemoDataSeeder demoSeeder,
    ILogger<DatabaseInitializer> logger)
{
    /// <summary>Applies pending migrations (creates the database if it does not exist). Never drops anything.</summary>
    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        logger.LogInformation("Applying {Count} pending migration(s): {Migrations}", pending.Count, string.Join(", ", pending));
        await db.Database.MigrateAsync(cancellationToken);
    }

    /// <summary>
    /// Seeds reference data (always) and demo data (only when <paramref name="includeDemoData"/>).
    /// Returns generated demo credentials for new users, to be written to the git-ignored credentials file.
    /// </summary>
    public async Task<IReadOnlyList<GeneratedCredential>> SeedAsync(bool includeDemoData, CancellationToken cancellationToken = default)
    {
        await referenceSeeder.SeedAsync(cancellationToken);
        return includeDemoData ? await demoSeeder.SeedAsync(cancellationToken) : [];
    }
}
