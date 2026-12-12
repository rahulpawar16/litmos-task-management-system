using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace TaskManagement.IntegrationTests.Api;

internal static class HttpTestExtensions
{
    public static async Task<JsonNode> ReadJsonAsync(this HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        return JsonNode.Parse(text) ?? throw new InvalidOperationException("Response body was empty.");
    }

    public static Task<HttpResponseMessage> PostJsonAsync(this HttpClient client, string url, object body) =>
        client.PostAsJsonAsync(url, body);

    public static Task<HttpResponseMessage> PatchJsonAsync(this HttpClient client, string url, object body) =>
        client.PatchAsync(url, JsonContent.Create(body));

    /// <summary>Asserts a ProblemDetails response with the given status and <c>code</c>; returns the body.</summary>
    public static async Task<JsonNode> AssertProblemAsync(this HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.Equal(code, body["code"]?.GetValue<string>());
        Assert.Equal((int)status, body["status"]?.GetValue<int>());
        Assert.False(string.IsNullOrEmpty(body["traceId"]?.GetValue<string>()));
        return body;
    }

    /// <summary>Asserts 400 validation_failed with an entry in <c>errors</c> for the field (key compared case-insensitively, ignoring a leading "$.").
    /// Message text is deliberately not asserted.</summary>
    public static async Task AssertValidationFailureAsync(this HttpResponseMessage response, string field)
    {
        var body = await response.AssertProblemAsync(HttpStatusCode.BadRequest, "validation_failed");
        var errors = body["errors"]?.AsObject() ?? throw new Xunit.Sdk.XunitException("Response has no 'errors' object.");
        var keys = errors.Select(kv => kv.Key.TrimStart('$', '.')).ToList();
        Assert.True(
            keys.Contains(field, StringComparer.OrdinalIgnoreCase),
            $"Expected an error for '{field}' but got: {string.Join(", ", errors.Select(kv => kv.Key))}");
    }
}
