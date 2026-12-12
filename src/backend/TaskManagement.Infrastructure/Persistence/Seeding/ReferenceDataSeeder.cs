using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TaskManagement.Application.Abstractions;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Infrastructure.Persistence.Seeding;

/// <summary>
/// Reference data required in EVERY environment: the single default project and (optionally) the first
/// administrator. Idempotent and safe to run repeatedly; never overwrites or deletes existing data.
/// </summary>
public sealed class ReferenceDataSeeder(
    TaskManagementDbContext db,
    IOptions<DefaultProjectOptions> projectOptions,
    IOptions<BootstrapAdminOptions> bootstrapOptions,
    IPasswordHasher passwordHasher,
    TimeProvider clock,
    ILogger<ReferenceDataSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await EnsureDefaultProjectAsync(cancellationToken);
        await EnsureBootstrapAdminAsync(cancellationToken);
    }

    private async Task EnsureDefaultProjectAsync(CancellationToken cancellationToken)
    {
        var existing = await db.Projects.IgnoreQueryFilters()
            .Where(p => p.IsDefault)
            .Select(p => new { p.Id, p.ProjectType })
            .SingleOrDefaultAsync(cancellationToken);

        var settings = projectOptions.Value;
        if (existing is not null)
        {
            if (existing.ProjectType != settings.ProjectType)
            {
                // Changing the classification of an existing project is an explicit, reviewed data change, not a config flip.
                logger.LogWarning(
                    "Default project exists with type {ExistingType}; configured type {ConfiguredType} is ignored.",
                    existing.ProjectType,
                    settings.ProjectType);
            }

            logger.LogInformation("Default project already present; nothing to do.");
            return;
        }

        db.Projects.Add(Project.CreateDefault(settings.Name, settings.Description, settings.ProjectType, clock.GetUtcNow().UtcDateTime));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Default project created with type {ProjectType}.", settings.ProjectType);
        }
        catch (DbUpdateException)
        {
            // A concurrent seeder may have won the race; the unique index guarantees there is still exactly one.
            db.ChangeTracker.Clear();
            if (!await db.Projects.IgnoreQueryFilters().AnyAsync(p => p.IsDefault, cancellationToken))
            {
                throw;
            }

            logger.LogInformation("Default project was created concurrently; nothing to do.");
        }
    }

    private async Task EnsureBootstrapAdminAsync(CancellationToken cancellationToken)
    {
        var settings = bootstrapOptions.Value;
        if (string.IsNullOrWhiteSpace(settings.AdminEmail) || string.IsNullOrWhiteSpace(settings.AdminPassword))
        {
            logger.LogInformation("Bootstrap admin not configured; skipping.");
            return;
        }

        if (await db.Users.AnyAsync(u => u.Role == Domain.Enums.UserRole.Admin, cancellationToken))
        {
            logger.LogInformation("An administrator already exists; bootstrap skipped.");
            return;
        }

        var admin = User.CreateAdmin(
            settings.AdminFullName ?? "Administrator",
            settings.AdminEmail,
            passwordHasher.Hash(settings.AdminPassword),
            clock.GetUtcNow().UtcDateTime);
        db.Users.Add(admin);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Bootstrap administrator created.");
    }
}
