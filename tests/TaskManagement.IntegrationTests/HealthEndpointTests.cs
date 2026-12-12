using System.Net;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TaskManagement.IntegrationTests;

public class HealthEndpointTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    // Test-only values generated at runtime; nothing here is a real secret and no database connection is opened.
    private readonly HttpClient _client = factory
        .WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));
            builder.UseSetting("ConnectionStrings:Default", "Server=.;Database=TaskManagement_Test_Unused;Integrated Security=true;TrustServerCertificate=true;");
        })
        .CreateClient();

    [Fact]
    public async Task GetHealth_WithoutToken_ReturnsOkHealthy()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
