using Microsoft.EntityFrameworkCore;

namespace TaskManagement.Infrastructure.Persistence;

/// <summary>
/// EF Core context. DbSets and entity configurations (IEntityTypeConfiguration) are added with the
/// database-design phase; the first migration needs explicit approval before it is created or applied.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
