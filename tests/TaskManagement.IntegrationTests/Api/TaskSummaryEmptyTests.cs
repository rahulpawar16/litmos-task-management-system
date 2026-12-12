using System.Net;

namespace TaskManagement.IntegrationTests.Api;

/// <summary>AC-33 zero state: a database with no tasks still returns every key.</summary>
public class TaskSummaryEmptyTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task GetSummary_NoTasks_ReturnsAllKeysWithZeros_AC33()
    {
        using var client = await fixture.ClientForAsync(fixture.Alice);

        var response = await client.GetAsync("/api/tasks/summary");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var summary = await response.ReadJsonAsync();
        Assert.Equal(0, summary["totalActive"]!.GetValue<int>());
        Assert.Equal(0, summary["assignedToMe"]!.GetValue<int>());
        foreach (var key in new[] { "backlog", "toDo", "inProgress", "done" })
        {
            Assert.Equal(0, summary["byStatus"]![key]!.GetValue<int>());
        }

        foreach (var key in new[] { "low", "medium", "high", "critical" })
        {
            Assert.Equal(0, summary["byPriority"]![key]!.GetValue<int>());
        }

        foreach (var key in new[] { "billable", "nonBillable" })
        {
            Assert.Equal(0, summary["byProjectType"]![key]!.GetValue<int>());
        }
    }
}
