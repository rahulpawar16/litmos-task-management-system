using System.Net;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Domain.Enums;

namespace TaskManagement.IntegrationTests.Api;

/// <summary>AC-02, AC-08, AC-09.</summary>
public class UsersEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private static object NewUser(string email) =>
        new { fullName = "Created Person", email, password = $"Aa1-{Guid.NewGuid():N}" };

    [Fact]
    public async Task CreateUser_AsAdmin_Returns201WithRoleUserAndNoPasswordHash_AC08()
    {
        using var admin = await fixture.ClientForAsync(fixture.Admin);
        var email = $"created-{Guid.NewGuid():N}@taskmanagement.test";

        var response = await admin.PostJsonAsync("/api/users", NewUser(email));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var body = await response.ReadJsonAsync();
        Assert.Equal("User", body["role"]!.GetValue<string>());
        Assert.True(body["isActive"]!.GetValue<bool>());
        Assert.Null(body["passwordHash"]);
        Assert.Null(body["password"]);
    }

    [Fact]
    public async Task CreateUser_BodyContainsRoleAdmin_CreatedRoleIsStillUser_AC02()
    {
        using var admin = await fixture.ClientForAsync(fixture.Admin);
        var email = $"created-{Guid.NewGuid():N}@taskmanagement.test";

        var response = await admin.PostJsonAsync("/api/users", new
        {
            fullName = "Created Person",
            email,
            password = $"Aa1-{Guid.NewGuid():N}",
            role = "Admin",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        await using var db = fixture.CreateContext();
        Assert.Equal(UserRole.User, (await db.Users.SingleAsync(u => u.Email == email)).Role);
    }

    [Fact]
    public async Task CreateUser_AsNormalUser_Returns403Forbidden_AC08()
    {
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.PostJsonAsync("/api/users", NewUser($"x-{Guid.NewGuid():N}@taskmanagement.test"));

        await response.AssertProblemAsync(HttpStatusCode.Forbidden, "forbidden");
    }

    [Fact]
    public async Task CreateUser_Anonymous_Returns401()
    {
        using var anonymous = fixture.Anonymous();

        var response = await anonymous.PostJsonAsync("/api/users", NewUser($"x-{Guid.NewGuid():N}@taskmanagement.test"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateUser_DuplicateEmail_Returns409()
    {
        using var admin = await fixture.ClientForAsync(fixture.Admin);

        var response = await admin.PostJsonAsync("/api/users", NewUser(fixture.Bob.Email));

        await response.AssertProblemAsync(HttpStatusCode.Conflict, "conflict");
    }

    [Fact]
    public async Task CreateUser_WeakPassword_Returns400()
    {
        using var admin = await fixture.ClientForAsync(fixture.Admin);

        var response = await admin.PostJsonAsync("/api/users", new { fullName = "Weak", email = $"w-{Guid.NewGuid():N}@taskmanagement.test", password = "short" });

        await response.AssertValidationFailureAsync("password");
    }

    [Fact]
    public async Task CreateUser_ThenLogin_NewUserCanSignInAsUser()
    {
        using var admin = await fixture.ClientForAsync(fixture.Admin);
        var email = $"created-{Guid.NewGuid():N}@taskmanagement.test";
        var password = $"Aa1-{Guid.NewGuid():N}";
        await admin.PostJsonAsync("/api/users", new { fullName = "Fresh Face", email, password });

        using var anonymous = fixture.Anonymous();
        var login = await anonymous.PostJsonAsync("/api/auth/login", new { email, password });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Lookup_AuthenticatedUser_ReturnsOnlyActiveUsersWithIdAndNameOrderedByName_AC09()
    {
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.GetAsync("/api/users/lookup");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = (await response.ReadJsonAsync()).AsArray();
        var ids = items.Select(i => i!["id"]!.GetValue<int>()).ToList();
        Assert.Contains(fixture.Admin.Id, ids);
        Assert.Contains(fixture.Alice.Id, ids);
        Assert.Contains(fixture.Bob.Id, ids);
        Assert.DoesNotContain(fixture.Dormant.Id, ids);
        foreach (var item in items)
        {
            Assert.Equal(["fullName", "id"], item!.AsObject().Select(kv => kv.Key).OrderBy(k => k, StringComparer.Ordinal));
        }

        var names = items.Select(i => i!["fullName"]!.GetValue<string>()).ToList();
        Assert.Equal(names.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList(), names);
    }

    [Fact]
    public async Task Lookup_Anonymous_Returns401()
    {
        using var anonymous = fixture.Anonymous();

        var response = await anonymous.GetAsync("/api/users/lookup");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
