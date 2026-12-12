using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Common.Exceptions;

namespace TaskManagement.Infrastructure.Persistence.Repositories;

internal sealed class UnitOfWork(TaskManagementDbContext context) : IUnitOfWork
{
    private const int DuplicateKeyIndex = 2601;
    private const int DuplicateKeyConstraint = 2627;
    private const string EmailIndexName = "UX_Users_Email";

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsDuplicateEmail(ex))
        {
            throw new ConflictException("A user with this email already exists.");
        }
    }

    private static bool IsDuplicateEmail(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: DuplicateKeyIndex or DuplicateKeyConstraint } sql
        && sql.Message.Contains(EmailIndexName, StringComparison.Ordinal);
}
