using System.Net;
using System.Text.Json.Nodes;

namespace TaskManagement.IntegrationTests.Api;

/// <summary>AC-19, AC-22..AC-26 against the known dataset in <see cref="TaskDatasetFixture"/>.</summary>
public class TaskListTests(TaskDatasetFixture fixture) : IClassFixture<TaskDatasetFixture>
{
    private async Task<JsonNode> ListAsync(string query = "", SeededUser? as_ = null)
    {
        using var client = await fixture.ClientForAsync(as_ ?? fixture.Alice);
        var response = await client.GetAsync("/api/tasks" + query);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadJsonAsync();
    }

    private static List<string> Titles(JsonNode page) =>
        page["items"]!.AsArray().Select(t => t!["title"]!.GetValue<string>()).ToList();

    private static List<string> SortedTitles(JsonNode page) => Titles(page).OrderBy(t => t, StringComparer.Ordinal).ToList();

    private async Task AssertBadRequestAsync(string query, string field)
    {
        using var client = await fixture.ClientForAsync(fixture.Alice);
        var response = await client.GetAsync("/api/tasks" + query);
        await response.AssertValidationFailureAsync(field);
    }

    [Fact]
    public async Task ListTasks_NoParameters_ReturnsAllActiveTasksNewestFirstWithEnvelope()
    {
        var page = await ListAsync();

        Assert.Equal(["Hotel", "Charlie", "Echo", "Alpha", "Foxtrot", "Bravo", "Delta"], Titles(page));
        Assert.Equal(1, page["page"]!.GetValue<int>());
        Assert.Equal(20, page["pageSize"]!.GetValue<int>());
        Assert.Equal(7, page["totalCount"]!.GetValue<int>());
        Assert.Equal(1, page["totalPages"]!.GetValue<int>());
        Assert.All(page["items"]!.AsArray(), t => Assert.Null(t!["projectId"]));
    }

    [Fact]
    public async Task ListTasks_SoftDeletedTask_IsExcludedFromListFiltersAndGetById_AC19()
    {
        var all = await ListAsync("?pageSize=100");
        var filtered = await ListAsync($"?status=ToDo&priority=Low&assignedToUserId={fixture.Alice.Id}");
        using var client = await fixture.ClientForAsync(fixture.Alice);
        var byId = await client.GetAsync($"/api/tasks/{fixture.Ids["Golf"]}");

        Assert.DoesNotContain("Golf", Titles(all));
        Assert.Empty(Titles(filtered));
        Assert.Equal(HttpStatusCode.NotFound, byId.StatusCode);
    }

    [Theory]
    [InlineData("Backlog", new[] { "Alpha", "Foxtrot" })]
    [InlineData("backlog", new[] { "Alpha", "Foxtrot" })]
    [InlineData("ToDo", new[] { "Bravo", "Echo" })]
    [InlineData("InProgress", new[] { "Charlie", "Hotel" })]
    [InlineData("Done", new[] { "Delta" })]
    public async Task ListTasks_FilterByStatus_ReturnsOnlyMatching_AC22(string status, string[] expected)
    {
        var page = await ListAsync($"?status={status}");

        Assert.Equal(expected, SortedTitles(page));
        Assert.Equal(expected.Length, page["totalCount"]!.GetValue<int>());
    }

    [Theory]
    [InlineData("Low", new[] { "Alpha" })]
    [InlineData("Medium", new[] { "Bravo", "Hotel" })]
    [InlineData("High", new[] { "Charlie", "Foxtrot" })]
    [InlineData("Critical", new[] { "Delta", "Echo" })]
    public async Task ListTasks_FilterByPriority_ReturnsOnlyMatching_AC22(string priority, string[] expected)
    {
        var page = await ListAsync($"?priority={priority}");

        Assert.Equal(expected, SortedTitles(page));
    }

    [Fact]
    public async Task ListTasks_FilterByAssignedToUserId_ReturnsOnlyThatAssignee_AC22()
    {
        var page = await ListAsync($"?assignedToUserId={fixture.Bob.Id}");

        Assert.Equal(["Bravo", "Delta", "Foxtrot"], SortedTitles(page));
        Assert.All(page["items"]!.AsArray(), t => Assert.Equal(fixture.Bob.Id, t!["assignedTo"]!["id"]!.GetValue<int>()));
    }

    [Fact]
    public async Task ListTasks_AssignedToMe_ReturnsCallersTasks_AC22()
    {
        var alice = await ListAsync("?assignedToMe=true", fixture.Alice);
        var bob = await ListAsync("?assignedToMe=true", fixture.Bob);

        Assert.Equal(["Alpha", "Charlie", "Echo", "Hotel"], SortedTitles(alice));
        Assert.Equal(["Bravo", "Delta", "Foxtrot"], SortedTitles(bob));
    }

    [Fact]
    public async Task ListTasks_AssignedToMeCombinedWithAssignedToUserId_Returns400()
    {
        await AssertBadRequestAsync($"?assignedToMe=true&assignedToUserId={fixture.Bob.Id}", "assignedToMe");
    }

    [Fact]
    public async Task ListTasks_FilterByProjectTypeBillable_ReturnsDefaultProjectTasks_AC22()
    {
        var page = await ListAsync("?projectType=Billable");

        Assert.Equal(["Alpha", "Bravo", "Charlie", "Delta", "Hotel"], SortedTitles(page));
        Assert.All(page["items"]!.AsArray(), t => Assert.Equal("Billable", t!["projectType"]!.GetValue<string>()));
    }

    [Fact]
    public async Task ListTasks_FilterByProjectTypeNonBillable_ReturnsOnlyNonBillableProjectTasks_AC22()
    {
        var page = await ListAsync("?projectType=NonBillable");

        Assert.Equal(["Echo", "Foxtrot"], SortedTitles(page));
        Assert.All(page["items"]!.AsArray(), t => Assert.Equal("NonBillable", t!["projectType"]!.GetValue<string>()));
    }

    [Fact]
    public async Task ListTasks_CombinedFilters_AreAnded_AC23()
    {
        var statusAndProject = await ListAsync("?status=ToDo&projectType=NonBillable");
        var three = await ListAsync($"?status=ToDo&priority=Critical&assignedToUserId={fixture.Alice.Id}");
        var disjoint = await ListAsync($"?status=Done&assignedToUserId={fixture.Alice.Id}");

        Assert.Equal(["Echo"], Titles(statusAndProject));
        Assert.Equal(["Echo"], Titles(three));
        Assert.Empty(Titles(disjoint));
    }

    [Fact]
    public async Task ListTasks_NoMatches_Returns200WithEmptyItemsAndZeroTotal_AC25()
    {
        var page = await ListAsync($"?status=Done&assignedToUserId={fixture.Alice.Id}");

        Assert.Empty(page["items"]!.AsArray());
        Assert.Equal(0, page["totalCount"]!.GetValue<int>());
        Assert.Equal(0, page["totalPages"]!.GetValue<int>());
    }

    [Theory]
    [InlineData("?status=Bogus", "status")]
    [InlineData("?status=2", "status")]
    [InlineData("?priority=Urgent", "priority")]
    [InlineData("?projectType=Mixed", "projectType")]
    [InlineData("?sortBy=assignee", "sortBy")]
    [InlineData("?sortDir=sideways", "sortDir")]
    [InlineData("?assignedToUserId=0", "assignedToUserId")]
    [InlineData("?page=0", "page")]
    [InlineData("?pageSize=0", "pageSize")]
    [InlineData("?pageSize=101", "pageSize")]
    public async Task ListTasks_InvalidParameter_Returns400NamingTheParameter_AC25_AC26(string query, string field)
    {
        await AssertBadRequestAsync(query, field);
    }

    [Fact]
    public async Task ListTasks_HostileAssigneeValue_IsRejectedAndDataIsUntouched()
    {
        using var client = await fixture.ClientForAsync(fixture.Alice);

        var response = await client.GetAsync("/api/tasks?assignedToUserId=1%20OR%201%3D1%3B%20DROP%20TABLE%20Tasks%3B--");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(7, (await ListAsync())["totalCount"]!.GetValue<int>());
    }

    [Fact]
    public async Task ListTasks_SortByCreatedDate_OrdersByCreationInBothDirections_AC24()
    {
        var asc = await ListAsync("?sortBy=createdDate&sortDir=asc");
        var desc = await ListAsync("?sortBy=createdDate&sortDir=desc");

        Assert.Equal(["Delta", "Bravo", "Foxtrot", "Alpha", "Echo", "Charlie", "Hotel"], Titles(asc));
        Assert.Equal(["Hotel", "Charlie", "Echo", "Alpha", "Foxtrot", "Bravo", "Delta"], Titles(desc));
    }

    [Fact]
    public async Task ListTasks_SortByTitle_OrdersAlphabeticallyInBothDirections_AC24()
    {
        var asc = await ListAsync("?sortBy=title&sortDir=asc");
        var desc = await ListAsync("?sortBy=title&sortDir=desc");

        Assert.Equal(["Alpha", "Bravo", "Charlie", "Delta", "Echo", "Foxtrot", "Hotel"], Titles(asc));
        Assert.Equal(["Hotel", "Foxtrot", "Echo", "Delta", "Charlie", "Bravo", "Alpha"], Titles(desc));
    }

    [Fact]
    public async Task ListTasks_SortByPriority_OrdersBySeverityLowToCriticalWithIdTiebreak_AC24()
    {
        var asc = await ListAsync("?sortBy=priority&sortDir=asc");
        var desc = await ListAsync("?sortBy=priority&sortDir=desc");

        Assert.Equal(["Alpha", "Bravo", "Hotel", "Charlie", "Foxtrot", "Delta", "Echo"], Titles(asc));
        Assert.Equal(["Echo", "Delta", "Foxtrot", "Charlie", "Hotel", "Bravo", "Alpha"], Titles(desc));
        Assert.Equal(
            ["Low", "Medium", "Medium", "High", "High", "Critical", "Critical"],
            asc["items"]!.AsArray().Select(t => t!["priority"]!.GetValue<string>()));
    }

    [Fact]
    public async Task ListTasks_Paging_ReturnsCorrectTotalsAndNonOverlappingPages_AC26()
    {
        var page1 = await ListAsync("?pageSize=3&page=1&sortBy=title&sortDir=asc");
        var page2 = await ListAsync("?pageSize=3&page=2&sortBy=title&sortDir=asc");
        var page3 = await ListAsync("?pageSize=3&page=3&sortBy=title&sortDir=asc");
        var page4 = await ListAsync("?pageSize=3&page=4&sortBy=title&sortDir=asc");

        Assert.Equal(["Alpha", "Bravo", "Charlie"], Titles(page1));
        Assert.Equal(["Delta", "Echo", "Foxtrot"], Titles(page2));
        Assert.Equal(["Hotel"], Titles(page3));
        Assert.Empty(Titles(page4));
        Assert.All(new[] { page1, page2, page3, page4 }, p =>
        {
            Assert.Equal(7, p["totalCount"]!.GetValue<int>());
            Assert.Equal(3, p["totalPages"]!.GetValue<int>());
            Assert.Equal(3, p["pageSize"]!.GetValue<int>());
        });
        Assert.Equal(2, page2["page"]!.GetValue<int>());
    }

    [Fact]
    public async Task ListTasks_PageSizeOf100_IsAccepted_AC26()
    {
        var page = await ListAsync("?pageSize=100");

        Assert.Equal(100, page["pageSize"]!.GetValue<int>());
    }

    [Fact]
    public async Task GetTask_ByIdOfNonBillableTask_ReturnsNonBillableProjectType_AC16()
    {
        using var client = await fixture.ClientForAsync(fixture.Carol);

        var response = await client.GetAsync($"/api/tasks/{fixture.Ids["Echo"]}");

        Assert.Equal("NonBillable", (await response.ReadJsonAsync())["projectType"]!.GetValue<string>());
    }
}
