using TaskManagement.Application.Users;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Abstractions;

public interface IUserRepository
{
    /// <summary>Returns the user (any active state) or null. Read-only use is fine; no tracking required.</summary>
    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Case-insensitive lookup by an email already normalised with <see cref="User.NormalizeEmail"/>.</summary>
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);

    /// <summary>Case-insensitive existence check by an email already normalised with <see cref="User.NormalizeEmail"/>.</summary>
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default);

    /// <summary>Stages the user for insertion; persisted by <see cref="IUnitOfWork"/>.</summary>
    Task AddAsync(User user, CancellationToken cancellationToken = default);

    /// <summary>Active users only, ordered by full name then id, projected to id + name.</summary>
    Task<IReadOnlyList<UserLookupItem>> ListActiveLookupAsync(CancellationToken cancellationToken = default);
}
