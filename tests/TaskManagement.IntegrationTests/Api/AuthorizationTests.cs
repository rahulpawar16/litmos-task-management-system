using System.Net;
using System.Net.Http.Json;

namespace TaskManagement.IntegrationTests.Api;

/// <summary>AC-06, AC-29 (no /api/projects), AC-47 (ProblemDetails), health.</summary>
public class AuthorizationTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private static readonly object TaskBody = new { title = "t", status = "ToDo", priority = "Low", assignedToUserId = 1 };

    public static TheoryData<string, string> ProtectedEndpoints => new()
    {
        { "GET", "/api/auth/me" },
        { "GET", "/api/users/lookup" },
        { "POST", "/api/users" },
        { "GET", "/api/tasks" },
        { "GET", "/api/tasks/summary" },
        { "GET", "/api/tasks/1" },
        { "POST", "/api/tasks" },
        { "PUT", "/api/tasks/1" },
        { "PATCH", "/api/tasks/1/status" },
        { "DELETE", "/api/tasks/1" },
    };

    private static HttpRequestMessage Request(string method, string url) => new(new HttpMethod(method), url)
    {
        Content = method is "POST" or "PUT" or "PATCH" ? JsonContent.Create(TaskBody) : null,
    };

    [Theory]
    [MemberData(nameof(ProtectedEndpoints))]
    public async Task ProtectedEndpoint_WithoutToken_Returns401_AC06(string method, string url)
    {
        using var client = fixture.Anonymous();

        var response = await client.SendAsync(Request(method, url));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsProblemDetailsWithUnauthorizedCode_AC47()
    {
        using var client = fixture.Anonymous();

        var response = await client.GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("unauthorized", (await response.ReadJsonAsync())["code"]?.GetValue<string>());
    }

    [Theory]
    [MemberData(nameof(ProtectedEndpoints))]
    public async Task ProtectedEndpoint_WithExpiredToken_Returns401_AC06(string method, string url)
    {
        using var client = fixture.ClientWithToken(fixture.ForgeToken(fixture.Alice.Id, lifetimeFromNow: TimeSpan.FromMinutes(-10)));

        var response = await client.SendAsync(Request(method, url));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetTasks_WithValidTokenSanityCheck_Returns200()
    {
        using var client = fixture.ClientWithToken(fixture.ForgeToken(fixture.Alice.Id));

        var response = await client.GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetTasks_TokenSignedWithDifferentKey_Returns401_AC06()
    {
        var otherKey = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48));
        using var client = fixture.ClientWithToken(fixture.ForgeToken(fixture.Alice.Id, signingKey: otherKey));

        var response = await client.GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetTasks_MalformedToken_Returns401_AC06()
    {
        using var client = fixture.ClientWithToken("not.a.jwt");

        var response = await client.GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetTasks_ValidTokenForInactiveUser_Returns401_AC06()
    {
        using var client = fixture.ClientWithToken(fixture.ForgeToken(fixture.Dormant.Id));

        var response = await client.GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetTasks_ValidTokenForNonexistentUser_Returns401_AC06()
    {
        using var client = fixture.ClientWithToken(fixture.ForgeToken(987_654));

        var response = await client.GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateUser_TokenWithUserRole_Returns403_AC08()
    {
        using var client = fixture.ClientWithToken(fixture.ForgeToken(fixture.Alice.Id, role: "User"));

        var response = await client.PostJsonAsync("/api/users", new { fullName = "X", email = "x@taskmanagement.test", password = "Aa1-xxxxxxxx" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/projects")]
    [InlineData("/api/projects/1")]
    public async Task ProjectsRoute_DoesNotExist_Returns404_AC29(string url)
    {
        using var client = await fixture.ClientForAsync(fixture.Admin);

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetHealth_Anonymous_ReturnsOkHealthy()
    {
        using var client = fixture.Anonymous();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
