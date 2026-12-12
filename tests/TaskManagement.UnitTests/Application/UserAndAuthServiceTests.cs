using TaskManagement.Application.Auth;
using TaskManagement.Application.Common.Exceptions;
using TaskManagement.Application.Users;
using TaskManagement.Domain.Enums;
using TaskManagement.UnitTests.Application.Fakes;

namespace TaskManagement.UnitTests.Application;

public class UserAndAuthServiceTests
{
    private const string GoodPassword = "Passw0rd1";

    private readonly FakeUserRepository _users = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly FakeUnitOfWork _uow = new();

    private UserService UserSvc() => new(_users, _hasher, _uow, new FixedTimeProvider(FixedTimeProvider.Default));

    private AuthService AuthSvc(int currentUserId = 1) =>
        new(UserSvc(), _users, _hasher, new FakeTokenService(), new FakeCurrentUser(currentUserId));

    private static async Task<ValidationException> Invalid(Func<Task> act) => await Assert.ThrowsAsync<ValidationException>(act);

    [Fact]
    public async Task CreateAsync_ValidRequest_StoresActiveUserRoleWithHashedPassword()
    {
        // AC-01, AC-02
        var result = await UserSvc().CreateAsync(new CreateUserRequest("  Jane Doe ", " Jane@Example.COM ", GoodPassword));

        var stored = Assert.Single(_users.Users);
        Assert.Equal(UserRole.User, stored.Role);
        Assert.True(stored.IsActive);
        Assert.Equal("jane@example.com", stored.Email);
        Assert.Equal("Jane Doe", stored.FullName);
        Assert.NotEqual(GoodPassword, stored.PasswordHash);
        Assert.Equal(1, _uow.SaveCount);
        Assert.Equal(UserRole.User, result.Role);
    }

    [Fact]
    public async Task CreateAsync_DuplicateEmailDifferentCase_ThrowsConflict()
    {
        // AC-03
        _users.Seed("Existing", "jane@example.com");

        await Assert.ThrowsAsync<ConflictException>(() =>
            UserSvc().CreateAsync(new CreateUserRequest("Jane", "JANE@Example.com", GoodPassword)));

        Assert.Single(_users.Users);
        Assert.Equal(0, _uow.SaveCount);
    }

    [Theory]
    [InlineData("short1A")]
    [InlineData("alllowercase1")]
    [InlineData("ALLUPPERCASE1")]
    [InlineData("NoDigitsHere")]
    [InlineData("")]
    [InlineData(null)]
    public async Task CreateAsync_WeakPassword_ThrowsValidationOnPassword(string? password)
    {
        var ex = await Invalid(() => UserSvc().CreateAsync(new CreateUserRequest("Jane", "j@x.com", password)));

        Assert.Contains("password", ex.Errors.Keys);
        Assert.Empty(_users.Users);
        Assert.Equal(0, _hasher.HashCalls);
    }

    [Fact]
    public async Task CreateAsync_PasswordOver128Chars_ThrowsValidation()
    {
        var ex = await Invalid(() => UserSvc().CreateAsync(new CreateUserRequest("Jane", "j@x.com", "Aa1" + new string('x', 126))));

        Assert.Contains("password", ex.Errors.Keys);
    }

    [Fact]
    public async Task CreateAsync_PasswordAtMinAndMaxLength_Succeeds()
    {
        await UserSvc().CreateAsync(new CreateUserRequest("A", "a@x.com", "Aa1xxxxx"));
        await UserSvc().CreateAsync(new CreateUserRequest("B", "b@x.com", "Aa1" + new string('x', 125)));

        Assert.Equal(2, _users.Users.Count);
    }

    [Theory]
    [InlineData(null, "j@x.com", "fullName")]
    [InlineData("  ", "j@x.com", "fullName")]
    [InlineData("Jane", null, "email")]
    [InlineData("Jane", "not-an-email", "email")]
    public async Task CreateAsync_InvalidNameOrEmail_ThrowsValidation(string? name, string? email, string field)
    {
        var ex = await Invalid(() => UserSvc().CreateAsync(new CreateUserRequest(name, email, GoodPassword)));

        Assert.Contains(field, ex.Errors.Keys);
    }

    [Fact]
    public async Task CreateAsync_FullNameOver100Chars_ThrowsValidation()
    {
        var ex = await Invalid(() => UserSvc().CreateAsync(new CreateUserRequest(new string('n', 101), "j@x.com", GoodPassword)));

        Assert.Contains("fullName", ex.Errors.Keys);
    }

    [Fact]
    public async Task LookupAsync_WithInactiveUserPresent_ReturnsOnlyActiveUsers()
    {
        // AC-09
        var active = _users.Seed("Active", "a@x.com");
        _users.Seed("Inactive", "i@x.com", active: false);

        var result = await UserSvc().LookupAsync();

        Assert.Equal(active.Id, Assert.Single(result).Id);
    }

    [Fact]
    public async Task RegisterAsync_ValidRequest_CreatesUserWithRoleUser()
    {
        // AC-01, AC-02
        var result = await AuthSvc().RegisterAsync(new RegisterRequest("Jane", "j@x.com", GoodPassword));

        Assert.Equal(UserRole.User, result.Role);
        Assert.Equal(UserRole.User, Assert.Single(_users.Users).Role);
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsTokenAndUser()
    {
        // AC-04
        var user = _users.Seed("Jane", "jane@x.com", password: GoodPassword);

        var result = await AuthSvc().LoginAsync(new LoginRequest(" JANE@x.com ", GoodPassword));

        Assert.Equal("token-for-" + user.Id, result.AccessToken);
        Assert.Equal(DateTimeKind.Utc, result.ExpiresAtUtc.Kind);
        Assert.Equal(user.Id, result.User.Id);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsInvalidCredentialsWithGenericMessage()
    {
        // AC-05
        _users.Seed("Jane", "jane@x.com", password: GoodPassword);

        var ex = await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            AuthSvc().LoginAsync(new LoginRequest("jane@x.com", "Wrong1234")));

        Assert.Equal(AuthService.InvalidCredentialsMessage, ex.Message);
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_ThrowsSameFailureAsWrongPassword()
    {
        // AC-05
        var ex = await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            AuthSvc().LoginAsync(new LoginRequest("nobody@x.com", GoodPassword)));

        Assert.Equal(AuthService.InvalidCredentialsMessage, ex.Message);
        Assert.Equal(1, _hasher.HashCalls);
    }

    [Fact]
    public async Task LoginAsync_InactiveUserWithCorrectPassword_ThrowsSameFailureAsWrongPassword()
    {
        // AC-05
        _users.Seed("Gone", "gone@x.com", active: false, password: GoodPassword);

        var ex = await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            AuthSvc().LoginAsync(new LoginRequest("gone@x.com", GoodPassword)));

        Assert.Equal(AuthService.InvalidCredentialsMessage, ex.Message);
    }

    [Theory]
    [InlineData(null, "x", "email")]
    [InlineData("  ", "x", "email")]
    [InlineData("a@x.com", null, "password")]
    [InlineData("a@x.com", "", "password")]
    public async Task LoginAsync_MissingFields_ThrowsValidation(string? email, string? password, string field)
    {
        var ex = await Invalid(() => AuthSvc().LoginAsync(new LoginRequest(email, password)));

        Assert.Contains(field, ex.Errors.Keys);
    }

    [Fact]
    public async Task GetCurrentAsync_ActiveUser_ReturnsProfile()
    {
        // AC-07
        var user = _users.Seed("Jane", "jane@x.com");

        var result = await AuthSvc(user.Id).GetCurrentAsync();

        Assert.Equal("jane@x.com", result.Email);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetCurrentAsync_InactiveOrMissingUser_ThrowsUnauthorized(bool missing)
    {
        // AC-06
        var id = missing ? 999 : _users.Seed("Gone", "gone@x.com", active: false).Id;

        await Assert.ThrowsAsync<UnauthorizedException>(() => AuthSvc(id).GetCurrentAsync());
    }
}
