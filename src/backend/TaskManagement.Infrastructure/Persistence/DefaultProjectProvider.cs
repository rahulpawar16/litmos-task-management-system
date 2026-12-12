using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TaskManagement.Application.Abstractions;

namespace TaskManagement.Infrastructure.Persistence;

/// <summary>Finds the default project by <c>IsDefault</c> (never by a fixed id) and caches the id briefly.</summary>
public sealed class DefaultProjectProvider(TaskManagementDbContext db, IMemoryCache cache) : IDefaultProjectProvider
{
    private const string CacheKey = "default-project-id";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public async Task<int> GetDefaultProjectIdAsync(CancellationToken cancellationToken = default)
    {
        if (cache.TryGetValue(CacheKey, out int cached))
        {
            return cached;
        }

        var id = await db.Projects
            .AsNoTracking()
            .Where(p => p.IsDefault && !p.IsDeleted)
            .Select(p => (int?)p.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (id is null)
        {
            throw new InvalidOperationException(
                "No default project exists. Run the seed command (dotnet run --project src/backend/TaskManagement.Api -- --seed).");
        }

        cache.Set(CacheKey, id.Value, CacheDuration);
        return id.Value;
    }
}
