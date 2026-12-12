using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Common;
using TaskManagement.Application.Common.Exceptions;
using TaskManagement.Application.Users;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Auth;

public sealed class AuthService(
    UserService userService,
    IUserRepository users,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    ICurrentUser currentUser)
{
    public const string InvalidCredentialsMessage = "Invalid email or password.";

    public Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default) =>
        userService.CreateAsync(new CreateUserRequest(request.FullName, request.Email, request.Password), cancellationToken);

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var errors = new ValidationErrors();
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            errors.Add("email", "Email is required.");
        }

        if (string.IsNullOrEmpty(request.Password))
        {
            errors.Add("password", "Password is required.");
        }

        errors.ThrowIfAny();

        var user = await users.GetByEmailAsync(User.NormalizeEmail(request.Email!), cancellationToken);
        if (user is null)
        {
            // Spend comparable time as a real verification so unknown emails are not distinguishable by latency.
            _ = passwordHasher.Hash(request.Password!);
            throw new InvalidCredentialsException(InvalidCredentialsMessage);
        }

        // Wrong password and inactive account are deliberately indistinguishable.
        if (!passwordHasher.Verify(user.PasswordHash, request.Password!) || !user.IsActive)
        {
            throw new InvalidCredentialsException(InvalidCredentialsMessage);
        }

        var token = tokenService.Issue(user);
        return new LoginResponse(token.Value, DateTime.SpecifyKind(token.ExpiresAtUtc, DateTimeKind.Utc), user.ToResponse());
    }

    public async Task<UserResponse> GetCurrentAsync(CancellationToken cancellationToken = default)
    {
        var user = await users.GetByIdAsync(currentUser.Id, cancellationToken);
        return user is { IsActive: true } ? user.ToResponse() : throw new UnauthorizedException("The session is no longer valid.");
    }
}
