using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TaskManagement.Domain.Entities;
using TaskManagement.IntegrationTests.Persistence;
using TaskManagement.Infrastructure.Persistence;
using TaskManagement.Infrastructure.Security;

namespace TaskManagement.IntegrationTests.Api;

public sealed record SeededUser(int Id, string FullName, string Email);

/// <summary>
/// One throw-away database (TaskManagement_Test_&lt;guid&gt;, via <see cref="DatabaseFixture"/>) plus one API host per test class.
/// The host runs in the "Testing" environment so appsettings.Development.json (the dev connection string) is never loaded.
/// The signing key and user passwords are random per run; nothing here is a real secret.
/// </summary>
public class ApiFixture : Xunit.IAsyncLifetime
{
    public const string Issuer = "TaskManagement";
    public const string Audience = "TaskManagement.Web";

    private readonly DatabaseFixture _database = new();
    private readonly ConcurrentDictionary<int, string> _tokens = new();

    public string SigningKey { get; } = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

    public string Password { get; } = $"Aa1-{Guid.NewGuid():N}";

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public int DefaultProjectId { get; private set; }

    public SeededUser Admin { get; private set; } = null!;

    public SeededUser Alice { get; private set; } = null!;

    public SeededUser Bob { get; private set; } = null!;

    public SeededUser Carol { get; private set; } = null!;

    public SeededUser Dormant { get; private set; } = null!;

    /// <summary>High by default so ordinary tests never hit the limiter; a dedicated fixture lowers it.</summary>
    protected virtual int AuthPermitLimit => 100_000;

    public TaskManagementDbContext CreateContext() => _database.CreateContext();

    public virtual async Task InitializeAsync()
    {
        await _database.InitializeAsync();

        await using var db = _database.CreateContext();
        await _database.CreateReferenceSeeder(db).SeedAsync();
        DefaultProjectId = (await db.Projects.SingleAsync(p => p.IsDefault)).Id;

        var hasher = new PasswordHasher();
        var hash = hasher.Hash(Password);
        var now = DateTime.UtcNow;
        var admin = User.CreateAdmin("Admin Test", "admin@taskmanagement.test", hash, now);
        var alice = User.Create("Alice Test", "alice@taskmanagement.test", hash, now);
        var bob = User.Create("Bob Test", "bob@taskmanagement.test", hash, now);
        var carol = User.Create("Carol Test", "carol@taskmanagement.test", hash, now);
        var dormant = User.Create("Dormant Test", "dormant@taskmanagement.test", hash, now);
        dormant.Deactivate();
        db.Users.AddRange(admin, alice, bob, carol, dormant);
        await db.SaveChangesAsync();

        Admin = Map(admin);
        Alice = Map(alice);
        Bob = Map(bob);
        Carol = Map(carol);
        Dormant = Map(dormant);

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Default", _database.ConnectionString);
            builder.UseSetting("Jwt:SigningKey", SigningKey);
            builder.UseSetting("RateLimiting:AuthPermitLimit", AuthPermitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture));
        });
    }

    public virtual async Task DisposeAsync()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }

        await _database.DisposeAsync();
    }

    public HttpClient Anonymous() => Factory.CreateClient();

    /// <summary>A client authenticated by logging in through the real /api/auth/login endpoint (token cached per user).</summary>
    public async Task<HttpClient> ClientForAsync(SeededUser user)
    {
        if (!_tokens.TryGetValue(user.Id, out var token))
        {
            using var anonymous = Anonymous();
            var response = await anonymous.PostAsJsonAsync("/api/auth/login", new { email = user.Email, password = Password });
            response.EnsureSuccessStatusCode();
            token = (await response.ReadJsonAsync())["accessToken"]!.GetValue<string>();
            _tokens[user.Id] = token;
        }

        return ClientWithToken(token);
    }

    public HttpClient ClientWithToken(string token)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    /// <summary>Signs a token like the API does, but lets the test choose key, lifetime and subject.</summary>
    public string ForgeToken(int userId, string role = "User", string? signingKey = null, TimeSpan? lifetimeFromNow = null)
    {
        var now = DateTime.UtcNow;
        var expires = now.Add(lifetimeFromNow ?? TimeSpan.FromMinutes(30));
        var notBefore = (lifetimeFromNow is { } l && l < TimeSpan.Zero) ? expires.AddHours(-1) : now.AddMinutes(-1);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            IssuedAt = notBefore,
            NotBefore = notBefore,
            Expires = expires,
            Claims = new Dictionary<string, object>
            {
                ["sub"] = userId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["role"] = role,
                ["jti"] = Guid.NewGuid().ToString("N"),
            },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey ?? SigningKey)), SecurityAlgorithms.HmacSha256),
        };
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }

    private static SeededUser Map(User user) => new(user.Id, user.FullName, user.Email);
}
