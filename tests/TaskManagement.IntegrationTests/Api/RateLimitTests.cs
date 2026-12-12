using System.Net;

namespace TaskManagement.IntegrationTests.Api;

/// <summary>Auth endpoints are rate limited; the limit is lowered here so the test is quick and deterministic.</summary>
public sealed class LowLimitApiFixture : ApiFixture
{
    public const int Limit = 3;

    protected override int AuthPermitLimit => Limit;
}

public class RateLimitTests(LowLimitApiFixture fixture) : IClassFixture<LowLimitApiFixture>
{
    [Fact]
    public async Task Login_MoreRequestsThanTheLimit_Returns429RateLimitedWithRetryAfter()
    {
        using var client = fixture.Anonymous();
        var attempt = new { email = fixture.Alice.Email, password = "Wrong-Passw0rd" };

        for (var i = 0; i < LowLimitApiFixture.Limit; i++)
        {
            var allowed = await client.PostJsonAsync("/api/auth/login", attempt);
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        var limited = await client.PostJsonAsync("/api/auth/login", attempt);

        await limited.AssertProblemAsync(HttpStatusCode.TooManyRequests, "rate_limited");
        Assert.True(limited.Headers.Contains("Retry-After"));
    }
}
