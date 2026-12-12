using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Common;
using TaskManagement.Application.Common.Exceptions;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Users;

public sealed class UserService(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    /// <summary>Creates an active user with role <c>User</c> (a role can never be chosen by the caller).</summary>
    public async Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        var errors = new ValidationErrors();
        UserInputValidator.Validate(errors, request.FullName, request.Email, request.Password);
        errors.ThrowIfAny();

        var email = User.NormalizeEmail(request.Email!);
        if (await users.EmailExistsAsync(email, cancellationToken))
        {
            throw new ConflictException("A user with this email already exists.");
        }

        var user = User.Create(request.FullName!, email, passwordHasher.Hash(request.Password!), timeProvider.GetUtcNow().UtcDateTime);
        await users.AddAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return user.ToResponse();
    }

    public Task<IReadOnlyList<UserLookupItem>> LookupAsync(CancellationToken cancellationToken = default) =>
        users.ListActiveLookupAsync(cancellationToken);
}
