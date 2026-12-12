using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Domain.Enums;

namespace TaskManagement.IntegrationTests.Api;

/// <summary>AC-10..AC-21, AC-19, AC-36 (create/get/update/status/delete and their permissions).</summary>
public class TaskEndpointTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private static string UniqueTitle() => $"Task {Guid.NewGuid():N}";

    private static object Body(string title, int assignee, string status = "ToDo", string priority = "Medium", string? description = "Some details") =>
        new { title, description, status, priority, assignedToUserId = assignee };

    private async Task<JsonNode> CreateAsync(SeededUser creator, SeededUser assignee, string? title = null, string status = "ToDo", string priority = "Medium")
    {
        using var client = await fixture.ClientForAsync(creator);
        var response = await client.PostJsonAsync("/api/tasks", Body(title ?? UniqueTitle(), assignee.Id, status, priority));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.ReadJsonAsync();
    }

    // ---------- create ----------

    [Fact]
    public async Task CreateTask_AssignedToSelf_Returns201WithDefaultProjectAndCreatorFromToken_AC10_AC13()
    {
        using var alice = await fixture.ClientForAsync(fixture.Alice);
        var title = UniqueTitle();

        var response = await alice.PostJsonAsync("/api/tasks", Body(title, fixture.Alice.Id, "InProgress", "High"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.ReadJsonAsync();
        var id = body["id"]!.GetValue<int>();
        Assert.Equal($"/api/tasks/{id}", response.Headers.Location?.OriginalString);
        Assert.Equal(title, body["title"]!.GetValue<string>());
        Assert.Equal("InProgress", body["status"]!.GetValue<string>());
        Assert.Equal("High", body["priority"]!.GetValue<string>());
        Assert.Equal("Billable", body["projectType"]!.GetValue<string>());
        Assert.Equal(fixture.Alice.Id, body["createdBy"]!["id"]!.GetValue<int>());
        Assert.Equal(fixture.Alice.Id, body["assignedTo"]!["id"]!.GetValue<int>());
        Assert.Null(body["projectId"]);
        Assert.Null(body["isDeleted"]);
        Assert.True(body["permissions"]!["canEdit"]!.GetValue<bool>());
        Assert.True(body["permissions"]!["canDelete"]!.GetValue<bool>());

        await using var db = fixture.CreateContext();
        Assert.Equal(fixture.DefaultProjectId, (await db.Tasks.SingleAsync(t => t.Id == id)).ProjectId);
    }

    [Fact]
    public async Task CreateTask_AssignedToAnotherActiveUser_Returns201_AC13()
    {
        var body = await CreateAsync(fixture.Alice, fixture.Bob);

        Assert.Equal(fixture.Bob.Id, body["assignedTo"]!["id"]!.GetValue<int>());
        Assert.Equal(fixture.Alice.Id, body["createdBy"]!["id"]!.GetValue<int>());
        Assert.Equal(fixture.Bob.FullName, body["assignedTo"]!["fullName"]!.GetValue<string>());
    }

    [Fact]
    public async Task CreateTask_BodyContainsProjectIdCreatedByAndIsDeleted_AreIgnored_AC11()
    {
        using var alice = await fixture.ClientForAsync(fixture.Alice);
        var title = UniqueTitle();

        var response = await alice.PostJsonAsync("/api/tasks", new
        {
            title,
            status = "ToDo",
            priority = "Low",
            assignedToUserId = fixture.Alice.Id,
            projectId = fixture.DefaultProjectId + 999,
            createdByUserId = fixture.Bob.Id,
            isDeleted = true,
            createdDate = "2001-01-01T00:00:00Z",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = (await response.ReadJsonAsync())["id"]!.GetValue<int>();
        await using var db = fixture.CreateContext();
        var stored = await db.Tasks.SingleAsync(t => t.Id == id);
        Assert.Equal(fixture.DefaultProjectId, stored.ProjectId);
        Assert.Equal(fixture.Alice.Id, stored.CreatedByUserId);
        Assert.False(stored.IsDeleted);
        Assert.True(stored.CreatedDate.Year > 2001);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CreateTask_InactiveOrNonexistentAssignee_Returns400AndPersistsNothing_AC12(bool inactive)
    {
        using var alice = await fixture.ClientForAsync(fixture.Alice);
        var title = UniqueTitle();
        var assigneeId = inactive ? fixture.Dormant.Id : 987_654;

        var response = await alice.PostJsonAsync("/api/tasks", Body(title, assigneeId));

        await response.AssertValidationFailureAsync("assignedToUserId");
        await using var db = fixture.CreateContext();
        Assert.False(await db.Tasks.AnyAsync(t => t.Title == title));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateTask_BlankTitle_Returns400_AC15(string title)
    {
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.PostJsonAsync("/api/tasks", Body(title, fixture.Alice.Id));

        await response.AssertValidationFailureAsync("title");
    }

    [Fact]
    public async Task CreateTask_TitleLongerThan200_Returns400_AC15()
    {
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.PostJsonAsync("/api/tasks", Body(new string('x', 201), fixture.Alice.Id));

        await response.AssertValidationFailureAsync("title");
    }

    [Fact]
    public async Task CreateTask_TitleOf200Characters_Returns201_AC15()
    {
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.PostJsonAsync("/api/tasks", Body(new string('y', 200), fixture.Alice.Id));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData("NotAStatus")]
    [InlineData(2)]
    public async Task CreateTask_InvalidStatus_Returns400WithStatusField_AC14(object status)
    {
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.PostJsonAsync("/api/tasks", new { title = UniqueTitle(), status, priority = "Low", assignedToUserId = fixture.Alice.Id });

        await response.AssertValidationFailureAsync("status");
    }

    [Theory]
    [InlineData("Urgent")]
    [InlineData(99)]
    public async Task CreateTask_InvalidPriority_Returns400WithPriorityField_AC14(object priority)
    {
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.PostJsonAsync("/api/tasks", new { title = UniqueTitle(), status = "ToDo", priority, assignedToUserId = fixture.Alice.Id });

        await response.AssertValidationFailureAsync("priority");
    }

    [Fact]
    public async Task CreateTask_MissingRequiredFields_Returns400ForEach()
    {
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.PostJsonAsync("/api/tasks", new { description = "only a description" });

        var body = await response.AssertProblemAsync(HttpStatusCode.BadRequest, "validation_failed");
        foreach (var field in new[] { "title", "status", "priority", "assignedToUserId" })
        {
            Assert.NotNull(body["errors"]![field]);
        }
    }

    // ---------- get ----------

    [Fact]
    public async Task GetTask_Existing_Returns200WithNamesAndProjectType_AC16()
    {
        var created = await CreateAsync(fixture.Alice, fixture.Bob);
        var id = created["id"]!.GetValue<int>();
        using var carol = await fixture.ClientForAsync(fixture.Carol);

        var response = await carol.GetAsync($"/api/tasks/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.Equal(fixture.Alice.FullName, body["createdBy"]!["fullName"]!.GetValue<string>());
        Assert.Equal(fixture.Bob.FullName, body["assignedTo"]!["fullName"]!.GetValue<string>());
        Assert.Equal("Billable", body["projectType"]!.GetValue<string>());
        Assert.False(body["permissions"]!["canEdit"]!.GetValue<bool>());
        Assert.False(body["permissions"]!["canDelete"]!.GetValue<bool>());
    }

    [Fact]
    public async Task GetTask_Unknown_Returns404NotFound_AC16()
    {
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.GetAsync("/api/tasks/987654");

        await response.AssertProblemAsync(HttpStatusCode.NotFound, "not_found");
    }

    // ---------- update ----------

    [Fact]
    public async Task UpdateTask_ByCreator_Returns200ChangesFieldsAndKeepsImmutables_AC17()
    {
        var created = await CreateAsync(fixture.Alice, fixture.Bob, priority: "Low");
        var id = created["id"]!.GetValue<int>();
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.PutAsJsonAsync($"/api/tasks/{id}", Body("Renamed " + id, fixture.Carol.Id, "Done", "Critical", "new text"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.Equal("Renamed " + id, body["title"]!.GetValue<string>());
        Assert.Equal("Done", body["status"]!.GetValue<string>());
        Assert.Equal("Critical", body["priority"]!.GetValue<string>());
        Assert.Equal(fixture.Carol.Id, body["assignedTo"]!["id"]!.GetValue<int>());
        Assert.Equal(fixture.Alice.Id, body["createdBy"]!["id"]!.GetValue<int>());
        Assert.Equal(created["createdDate"]!.GetValue<DateTime>(), body["createdDate"]!.GetValue<DateTime>());
        Assert.True(body["modifiedDate"]!.GetValue<DateTime>() > created["modifiedDate"]!.GetValue<DateTime>());
        await using var db = fixture.CreateContext();
        Assert.Equal(fixture.DefaultProjectId, (await db.Tasks.SingleAsync(t => t.Id == id)).ProjectId);
    }

    [Fact]
    public async Task UpdateTask_ByAssignee_Returns200_AC20()
    {
        var created = await CreateAsync(fixture.Alice, fixture.Bob);
        using var bob = await fixture.ClientForAsync(fixture.Bob);

        var response = await bob.PutAsJsonAsync($"/api/tasks/{created["id"]}", Body("By assignee", fixture.Bob.Id));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UpdateTask_ByAdmin_Returns200_AC20()
    {
        var created = await CreateAsync(fixture.Alice, fixture.Bob);
        using var admin = await fixture.ClientForAsync(fixture.Admin);

        var response = await admin.PutAsJsonAsync($"/api/tasks/{created["id"]}", Body("By admin", fixture.Bob.Id));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UpdateTask_ByUserWhoIsNeitherCreatorNorAssignee_Returns403AndChangesNothing_AC20()
    {
        var created = await CreateAsync(fixture.Alice, fixture.Bob);
        var id = created["id"]!.GetValue<int>();
        using var carol = await fixture.ClientForAsync(fixture.Carol);

        var response = await carol.PutAsJsonAsync($"/api/tasks/{id}", Body("Hijacked", fixture.Carol.Id));

        await response.AssertProblemAsync(HttpStatusCode.Forbidden, "forbidden");
        await using var db = fixture.CreateContext();
        Assert.Equal(created["title"]!.GetValue<string>(), (await db.Tasks.SingleAsync(t => t.Id == id)).Title);
    }

    [Fact]
    public async Task UpdateTask_ReassignToInactiveUser_Returns400AndAssigneeUnchanged_AC12()
    {
        var created = await CreateAsync(fixture.Alice, fixture.Bob);
        var id = created["id"]!.GetValue<int>();
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.PutAsJsonAsync($"/api/tasks/{id}", Body("Try inactive", fixture.Dormant.Id));

        await response.AssertValidationFailureAsync("assignedToUserId");
        await using var db = fixture.CreateContext();
        Assert.Equal(fixture.Bob.Id, (await db.Tasks.SingleAsync(t => t.Id == id)).AssignedToUserId);
    }

    [Fact]
    public async Task UpdateTask_AssigneeUnchangedButNowInactive_StillReturns200()
    {
        // Assignee check applies only when the assignee changed (contract section 4, PUT).
        var temp = await CreateTemporaryUserAsync();
        var created = await CreateAsync(fixture.Alice, temp);
        var id = created["id"]!.GetValue<int>();
        await using (var db = fixture.CreateContext())
        {
            (await db.Users.SingleAsync(u => u.Id == temp.Id)).Deactivate();
            await db.SaveChangesAsync();
        }

        using var alice = await fixture.ClientForAsync(fixture.Alice);
        var response = await alice.PutAsJsonAsync($"/api/tasks/{id}", Body("Edited while assignee inactive", temp.Id, "Done"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task UpdateTask_InvalidBody_Returns400()
    {
        var created = await CreateAsync(fixture.Alice, fixture.Alice);
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.PutAsJsonAsync($"/api/tasks/{created["id"]}", Body("", fixture.Alice.Id));

        await response.AssertValidationFailureAsync("title");
    }

    [Fact]
    public async Task UpdateTask_Unknown_Returns404()
    {
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.PutAsJsonAsync("/api/tasks/987654", Body(UniqueTitle(), fixture.Alice.Id));

        await response.AssertProblemAsync(HttpStatusCode.NotFound, "not_found");
    }

    // ---------- status ----------

    [Fact]
    public async Task PatchStatus_ByCreator_ChangesOnlyStatusAndModifiedDate_AC18()
    {
        var created = await CreateAsync(fixture.Alice, fixture.Bob, status: "Backlog", priority: "High");
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.PatchJsonAsync($"/api/tasks/{created["id"]}/status", new { status = "Done" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.Equal("Done", body["status"]!.GetValue<string>());
        Assert.Equal(created["title"]!.GetValue<string>(), body["title"]!.GetValue<string>());
        Assert.Equal(created["description"]?.GetValue<string>(), body["description"]?.GetValue<string>());
        Assert.Equal("High", body["priority"]!.GetValue<string>());
        Assert.Equal(fixture.Bob.Id, body["assignedTo"]!["id"]!.GetValue<int>());
        Assert.True(body["modifiedDate"]!.GetValue<DateTime>() > created["modifiedDate"]!.GetValue<DateTime>());
    }

    [Fact]
    public async Task PatchStatus_ByAssigneeAndAdmin_Returns200_AC20()
    {
        var created = await CreateAsync(fixture.Alice, fixture.Bob);
        using var bob = await fixture.ClientForAsync(fixture.Bob);
        using var admin = await fixture.ClientForAsync(fixture.Admin);

        var byAssignee = await bob.PatchJsonAsync($"/api/tasks/{created["id"]}/status", new { status = "InProgress" });
        var byAdmin = await admin.PatchJsonAsync($"/api/tasks/{created["id"]}/status", new { status = "Done" });

        Assert.Equal(HttpStatusCode.OK, byAssignee.StatusCode);
        Assert.Equal(HttpStatusCode.OK, byAdmin.StatusCode);
    }

    [Fact]
    public async Task PatchStatus_ByOutsider_Returns403_AC20()
    {
        var created = await CreateAsync(fixture.Alice, fixture.Bob, status: "ToDo");
        using var carol = await fixture.ClientForAsync(fixture.Carol);

        var response = await carol.PatchJsonAsync($"/api/tasks/{created["id"]}/status", new { status = "Done" });

        await response.AssertProblemAsync(HttpStatusCode.Forbidden, "forbidden");
    }

    [Theory]
    [InlineData("Finished")]
    [InlineData(3)]
    public async Task PatchStatus_InvalidStatus_Returns400_AC14(object status)
    {
        var created = await CreateAsync(fixture.Alice, fixture.Alice);
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.PatchJsonAsync($"/api/tasks/{created["id"]}/status", new { status });

        await response.AssertValidationFailureAsync("status");
    }

    [Fact]
    public async Task PatchStatus_Unknown_Returns404()
    {
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.PatchJsonAsync("/api/tasks/987654/status", new { status = "Done" });

        await response.AssertProblemAsync(HttpStatusCode.NotFound, "not_found");
    }

    // ---------- delete ----------

    [Fact]
    public async Task DeleteTask_ByCreator_Returns204KeepsRowAndHidesItEverywhere_AC19()
    {
        var created = await CreateAsync(fixture.Alice, fixture.Bob);
        var id = created["id"]!.GetValue<int>();
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.DeleteAsync($"/api/tasks/{id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await alice.GetAsync($"/api/tasks/{id}")).StatusCode);
        var list = await (await alice.GetAsync($"/api/tasks?pageSize=100&assignedToUserId={fixture.Bob.Id}")).ReadJsonAsync();
        Assert.DoesNotContain(list["items"]!.AsArray(), t => t!["id"]!.GetValue<int>() == id);
        await using var db = fixture.CreateContext();
        var row = await db.Tasks.IgnoreQueryFilters().SingleAsync(t => t.Id == id);
        Assert.True(row.IsDeleted);
    }

    [Fact]
    public async Task DeleteTask_Twice_SecondReturns404_AC19()
    {
        var created = await CreateAsync(fixture.Alice, fixture.Alice);
        using var alice = await fixture.ClientForAsync(fixture.Alice);
        await alice.DeleteAsync($"/api/tasks/{created["id"]}");

        var second = await alice.DeleteAsync($"/api/tasks/{created["id"]}");

        await second.AssertProblemAsync(HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task DeleteTask_ByAssigneeWhoIsNotCreator_Returns403AndTaskRemains_AC21()
    {
        var created = await CreateAsync(fixture.Alice, fixture.Bob);
        var id = created["id"]!.GetValue<int>();
        using var bob = await fixture.ClientForAsync(fixture.Bob);

        var response = await bob.DeleteAsync($"/api/tasks/{id}");

        await response.AssertProblemAsync(HttpStatusCode.Forbidden, "forbidden");
        Assert.Equal(HttpStatusCode.OK, (await bob.GetAsync($"/api/tasks/{id}")).StatusCode);
    }

    [Fact]
    public async Task DeleteTask_ByAdmin_Returns204_AC21()
    {
        var created = await CreateAsync(fixture.Alice, fixture.Bob);
        using var admin = await fixture.ClientForAsync(fixture.Admin);

        var response = await admin.DeleteAsync($"/api/tasks/{created["id"]}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task DeleteTask_Unknown_Returns404()
    {
        using var alice = await fixture.ClientForAsync(fixture.Alice);

        var response = await alice.DeleteAsync("/api/tasks/987654");

        await response.AssertProblemAsync(HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task UpdateAndPatchStatus_OnSoftDeletedTask_Return404()
    {
        var created = await CreateAsync(fixture.Alice, fixture.Alice);
        var id = created["id"]!.GetValue<int>();
        using var alice = await fixture.ClientForAsync(fixture.Alice);
        await alice.DeleteAsync($"/api/tasks/{id}");

        var put = await alice.PutAsJsonAsync($"/api/tasks/{id}", Body(UniqueTitle(), fixture.Alice.Id));
        var patch = await alice.PatchJsonAsync($"/api/tasks/{id}/status", new { status = "Done" });

        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, patch.StatusCode);
    }

    [Fact]
    public async Task Summary_AfterDeletingATask_ExcludesItFromEveryFigure_AC34()
    {
        var created = await CreateAsync(fixture.Alice, fixture.Alice, status: "Backlog", priority: "Critical");
        using var alice = await fixture.ClientForAsync(fixture.Alice);
        var before = await (await alice.GetAsync("/api/tasks/summary")).ReadJsonAsync();

        await alice.DeleteAsync($"/api/tasks/{created["id"]}");
        var after = await (await alice.GetAsync("/api/tasks/summary")).ReadJsonAsync();

        Assert.Equal(-1, after["totalActive"]!.GetValue<int>() - before["totalActive"]!.GetValue<int>());
        Assert.Equal(-1, after["byStatus"]!["backlog"]!.GetValue<int>() - before["byStatus"]!["backlog"]!.GetValue<int>());
        Assert.Equal(-1, after["byPriority"]!["critical"]!.GetValue<int>() - before["byPriority"]!["critical"]!.GetValue<int>());
        Assert.Equal(-1, after["byProjectType"]!["billable"]!.GetValue<int>() - before["byProjectType"]!["billable"]!.GetValue<int>());
        Assert.Equal(-1, after["assignedToMe"]!.GetValue<int>() - before["assignedToMe"]!.GetValue<int>());
    }

    private async Task<SeededUser> CreateTemporaryUserAsync()
    {
        using var admin = await fixture.ClientForAsync(fixture.Admin);
        var email = $"temp-{Guid.NewGuid():N}@taskmanagement.test";
        var response = await admin.PostJsonAsync("/api/users", new { fullName = "Temp Assignee", email, password = fixture.Password });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return new SeededUser((await response.ReadJsonAsync())["id"]!.GetValue<int>(), "Temp Assignee", email);
    }
}
