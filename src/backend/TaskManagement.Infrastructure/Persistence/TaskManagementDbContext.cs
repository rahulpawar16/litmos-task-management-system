using Microsoft.EntityFrameworkCore;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.Infrastructure.Persistence;

/// <summary>
/// EF Core context (Code First). Entity mappings live in <c>Persistence/Configurations</c>.
/// Soft-deleted tasks and projects are hidden by global query filters; historical rows are reachable only through
/// an explicit <c>IgnoreQueryFilters()</c> in a deliberately named operation (e.g., the seeders).
/// </summary>
public sealed class TaskManagementDbContext(DbContextOptions<TaskManagementDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TaskManagementDbContext).Assembly);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ThrowIfPhysicalDeleteRequested();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ThrowIfPhysicalDeleteRequested();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>Tasks, projects and users are historical data: deletion is soft (IsDeleted) or deactivation (IsActive).</summary>
    private void ThrowIfPhysicalDeleteRequested()
    {
        var offender = ChangeTracker.Entries()
            .FirstOrDefault(e => e.State == EntityState.Deleted && e.Entity is TaskItem or Project or User);

        if (offender is not null)
        {
            throw new DomainRuleException(
                $"Physical deletion of {offender.Metadata.ClrType.Name} is not allowed. Use soft deletion or deactivation.");
        }
    }
}
