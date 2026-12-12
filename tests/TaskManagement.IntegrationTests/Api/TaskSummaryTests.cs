using System.Net;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;

namespace TaskManagement.IntegrationTests.Api;

/// <summary>AC-33..AC-36 against the known dataset (7 active tasks, 1 soft-deleted) in <see cref="TaskDatasetFixture"/>.</summary>
public class TaskSummaryTests(TaskDatasetFixture fixture) : IClassFixture<TaskDatasetFixture>
{
    private async Task<JsonNode> SummaryAsync(SeededUser user, string query = "")
    {
        using var client = await fixture.ClientForAsync(user);
        var response = await client.GetAsync("/api/tasks/summary" + query);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadJsonAsync();
    }

    [Fact]
    public async Task GetSummary_KnownDataset_ReturnsCountsByStatusPriorityAndProjectType_AC33()
    {
        var summary = await SummaryAsync(fixture.Alice);

        Assert.Equal(7, summary["totalActive"]!.GetValue<int>());
        Assert.Equal(2, summary["byStatus"]!["backlog"]!.GetValue<int>());
        Assert.Equal(2, summary["byStatus"]!["toDo"]!.GetValue<int>());
        Assert.Equal(2, summary["byStatus"]!["inProgress"]!.GetValue<int>());
        Assert.Equal(1, summary["byStatus"]!["done"]!.GetValue<int>());
        Assert.Equal(1, summary["byPriority"]!["low"]!.GetValue<int>());
        Assert.Equal(2, summary["byPriority"]!["medium"]!.GetValue<int>());
        Assert.Equal(2, summary["byPriority"]!["high"]!.GetValue<int>());
        Assert.Equal(2, summary["byPriority"]!["critical"]!.GetValue<int>());
        Assert.Equal(5, summary["byProjectType"]!["billable"]!.GetValue<int>());
        Assert.Equal(2, summary["byProjectType"]!["nonBillable"]!.GetValue<int>());
    }

    [Fact]
    public async Task GetSummary_AssignedToMe_IsPerCaller_AC33()
    {
        var alice = await SummaryAsync(fixture.Alice);
        var bob = await SummaryAsync(fixture.Bob);
        var admin = await SummaryAsync(fixture.Admin);

        Assert.Equal(4, alice["assignedToMe"]!.GetValue<int>());
        Assert.Equal(3, bob["assignedToMe"]!.GetValue<int>());
        Assert.Equal(0, admin["assignedToMe"]!.GetValue<int>());
        Assert.Equal(7, admin["totalActive"]!.GetValue<int>());
    }

    [Fact]
    public async Task GetSummary_SoftDeletedTask_IsExcludedFromEveryFigure_AC34()
    {
        // The deleted task (Golf) is ToDo, Low, Billable and assigned to Alice; the figures above already exclude it.
        var summary = await SummaryAsync(fixture.Alice);

        Assert.Equal(2, summary["byStatus"]!["toDo"]!.GetValue<int>());
        Assert.Equal(1, summary["byPriority"]!["low"]!.GetValue<int>());
        Assert.Equal(5, summary["byProjectType"]!["billable"]!.GetValue<int>());
        Assert.Equal(4, summary["assignedToMe"]!.GetValue<int>());
        await using var db = fixture.CreateContext();
        Assert.True((await db.Tasks.IgnoreQueryFilters().SingleAsync(t => t.Id == fixture.Ids["Golf"])).IsDeleted);
    }

    [Fact]
    public async Task GetSummary_Route_IsNotCapturedByIdRoute_AC36()
    {
        using var client = await fixture.ClientForAsync(fixture.Alice);

        var response = await client.GetAsync("/api/tasks/summary");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull((await response.ReadJsonAsync())["totalActive"]);
    }

    [Fact]
    public async Task GetSummary_HostileQueryString_IsIgnoredAndTablesSurvive_AC35()
    {
        var summary = await SummaryAsync(fixture.Alice, "?userId=1%3B%20DROP%20TABLE%20Tasks%3B--&assignedToMe=1%20OR%201%3D1");

        Assert.Equal(7, summary["totalActive"]!.GetValue<int>());
        Assert.Equal(4, summary["assignedToMe"]!.GetValue<int>());
        await using var db = fixture.CreateContext();
        Assert.Equal(8, await db.Tasks.IgnoreQueryFilters().CountAsync());
    }
}
