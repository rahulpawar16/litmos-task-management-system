namespace TaskManagement.Application.Abstractions;

/// <summary>Commits all pending repository changes in one transaction.</summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Persists pending changes. Implementations translate a unique-email violation into
    /// <see cref="Common.Exceptions.ConflictException"/> (race between the existence check and the insert).
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
