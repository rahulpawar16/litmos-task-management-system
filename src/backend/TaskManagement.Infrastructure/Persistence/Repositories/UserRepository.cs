using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Users;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(TaskManagementDbContext context) : IUserRepository
{
    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        context.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    // Emails are stored trimmed + lower-cased (UX_Users_Email), so an equality match on the normalised value is exact.
    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        context.Users.FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        context.Users.AsNoTracking().AnyAsync(u => u.Email == normalizedEmail, cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken = default) =>
        await context.Users.AddAsync(user, cancellationToken);

    public async Task<IReadOnlyList<UserLookupItem>> ListActiveLookupAsync(CancellationToken cancellationToken = default) =>
        await context.Users.AsNoTracking()
            .Where(u => u.IsActive)
            .OrderBy(u => u.FullName).ThenBy(u => u.Id)
            .Select(u => new UserLookupItem(u.Id, u.FullName))
            .ToListAsync(cancellationToken);
}
