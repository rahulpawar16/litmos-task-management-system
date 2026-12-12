using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using TaskManagement.Domain.Enums;

namespace TaskManagement.IntegrationTests.Api;

/// <summary>AC-01..AC-05, AC-07.</summary>
public class AuthEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private object NewRegistration(string email, string password) => new { fullName = "Reg Tester", email, password };

    [Fact]
    public async Task Register_ValidRequest_Returns201UserWithHashedPasswordStored_AC01()
    {
        using var client = fixture.Anonymous();
        var email = $"reg-{Guid.NewGuid():N}@taskmanagement.test";
        var password = $"Aa1-{Guid.NewGuid():N}";

        var response = await client.PostJsonAsync("/api/auth/register", NewRegistration(email, password));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/auth/me", response.Headers.Location?.OriginalString);
        var body = await response.ReadJsonAsync();
        Assert.Equal("User", body["role"]!.GetValue<string>());
        Assert.True(body["isActive"]!.GetValue<bool>());
        Assert.Equal(email, body["email"]!.GetValue<string>());
        Assert.Null(body["passwordHash"]);
        Assert.Null(body["password"]);

        await using var db = fixture.CreateContext();
        var stored = await db.Users.SingleAsync(u => u.Email == email);
        Assert.Equal(UserRole.User, stored.Role);
        Assert.True(stored.IsActive);
        Assert.NotEqual(password, stored.PasswordHash);
        Assert.False(string.IsNullOrWhiteSpace(stored.PasswordHash));
    }

    [Fact]
    public async Task Register_BodyContainsRoleAdmin_RoleIsStillUser_AC02()
    {
        using var client = fixture.Anonymous();
        var email = $"reg-{Guid.NewGuid():N}@taskmanagement.test";

        var response = await client.PostJsonAsync("/api/auth/register", new
        {
            fullName = "Sneaky",
            email,
            password = $"Aa1-{Guid.NewGuid():N}",
            role = "Admin",
            isActive = false,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("User", (await response.ReadJsonAsync())["role"]!.GetValue<string>());
        await using var db = fixture.CreateContext();
        var stored = await db.Users.SingleAsync(u => u.Email == email);
        Assert.Equal(UserRole.User, stored.Role);
        Assert.True(stored.IsActive);
    }

    [Theory]
    [InlineData("Sh0rt")]
    [InlineData("alllowercase1")]
    [InlineData("ALLUPPERCASE1")]
    [InlineData("NoDigitsHere")]
    public async Task Register_WeakPassword_Returns400WithPasswordError(string password)
    {
        using var client = fixture.Anonymous();

        var response = await client.PostJsonAsync("/api/auth/register", NewRegistration($"weak-{Guid.NewGuid():N}@taskmanagement.test", password));

        await response.AssertValidationFailureAsync("password");
    }

    [Fact]
    public async Task Register_InvalidEmailAndBlankName_Returns400WithFieldErrors()
    {
        using var client = fixture.Anonymous();

        var response = await client.PostJsonAsync("/api/auth/register", new { fullName = "  ", email = "not-an-email", password = $"Aa1-{Guid.NewGuid():N}" });

        var body = await response.AssertProblemAsync(HttpStatusCode.BadRequest, "validation_failed");
        Assert.NotNull(body["errors"]!["email"]);
        Assert.NotNull(body["errors"]!["fullName"]);
    }

    [Fact]
    public async Task Register_DuplicateEmailDifferentCase_Returns409Conflict_AC03()
    {
        using var client = fixture.Anonymous();

        var response = await client.PostJsonAsync("/api/auth/register", NewRegistration(fixture.Alice.Email.ToUpperInvariant(), $"Aa1-{Guid.NewGuid():N}"));

        await response.AssertProblemAsync(HttpStatusCode.Conflict, "conflict");
    }

    [Fact]
    public async Task Login_ValidCredentials_Returns200WithJwtContainingIdRoleExpiry_AC04()
    {
        using var client = fixture.Anonymous();

        var response = await client.PostJsonAsync("/api/auth/login", new { email = fixture.Alice.Email, password = fixture.Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadJsonAsync();
        var token = new JsonWebTokenHandler().ReadJsonWebToken(body["accessToken"]!.GetValue<string>());
        Assert.Equal(fixture.Alice.Id.ToString(), token.GetClaim("sub").Value);
        Assert.Equal("User", token.GetClaim("role").Value);
        Assert.True(token.ValidTo > DateTime.UtcNow);
        Assert.True(body["expiresAtUtc"]!.GetValue<DateTime>() > DateTime.UtcNow);
        Assert.Equal(fixture.Alice.Id, body["user"]!["id"]!.GetValue<int>());
        Assert.Null(body["user"]!["passwordHash"]);
    }

    [Fact]
    public async Task Login_AdminAccount_TokenCarriesAdminRole()
    {
        using var client = fixture.Anonymous();

        var response = await client.PostJsonAsync("/api/auth/login", new { email = fixture.Admin.Email, password = fixture.Password });

        var token = new JsonWebTokenHandler().ReadJsonWebToken((await response.ReadJsonAsync())["accessToken"]!.GetValue<string>());
        Assert.Equal("Admin", token.GetClaim("role").Value);
    }

    [Fact]
    public async Task Login_WrongPasswordUnknownEmailAndInactiveUser_AreIdentical401InvalidCredentials_AC05()
    {
        using var client = fixture.Anonymous();
        var attempts = new object[]
        {
            new { email = fixture.Alice.Email, password = "Wrong-Passw0rd" },
            new { email = $"nobody-{Guid.NewGuid():N}@taskmanagement.test", password = fixture.Password },
            new { email = fixture.Dormant.Email, password = fixture.Password },
        };

        var problems = new List<(string? Title, string? Detail, string? Code)>();
        foreach (var attempt in attempts)
        {
            var response = await client.PostJsonAsync("/api/auth/login", attempt);
            var body = await response.AssertProblemAsync(HttpStatusCode.Unauthorized, "invalid_credentials");
            problems.Add((body["title"]?.GetValue<string>(), body["detail"]?.GetValue<string>(), body["code"]?.GetValue<string>()));
        }

        Assert.Single(problems.Distinct());
    }

    [Fact]
    public async Task Login_MissingFields_Returns400()
    {
        using var client = fixture.Anonymous();

        var response = await client.PostJsonAsync("/api/auth/login", new { email = "", password = "" });

        await response.AssertValidationFailureAsync("email");
    }

    [Fact]
    public async Task GetMe_ValidToken_ReturnsCallerWithoutPasswordData_AC07()
    {
        using var client = await fixture.ClientForAsync(fixture.Bob);

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.Equal(fixture.Bob.Id, body["id"]!.GetValue<int>());
        Assert.Equal(fixture.Bob.FullName, body["fullName"]!.GetValue<string>());
        Assert.Equal(fixture.Bob.Email, body["email"]!.GetValue<string>());
        Assert.Equal("User", body["role"]!.GetValue<string>());
        Assert.Null(body["passwordHash"]);
        Assert.Null(body["password"]);
    }

    [Fact]
    public async Task GetMe_NoToken_Returns401_AC06()
    {
        using var client = fixture.Anonymous();

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetMe_ValidTokenOfInactiveUser_Returns401_AC06()
    {
        using var client = fixture.ClientWithToken(fixture.ForgeToken(fixture.Dormant.Id));

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
