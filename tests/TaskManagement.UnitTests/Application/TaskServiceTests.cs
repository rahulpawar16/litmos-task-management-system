using TaskManagement.Application.Common.Exceptions;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.UnitTests.Application.Fakes;

namespace TaskManagement.UnitTests.Application;

public class TaskServiceTests
{
    private readonly FakeUserRepository _users = new();
    private readonly FakeTaskRepository _tasks;
    private readonly FakeUnitOfWork _uow = new();
    private readonly FakeDefaultProjectProvider _project = new(42);
    private readonly FakeSummaryReader _summary = new();
    private readonly User _creator;
    private readonly User _assignee;
    private readonly User _outsider;
    private readonly User _admin;
    private readonly User _inactive;

    public TaskServiceTests()
    {
        _tasks = new FakeTaskRepository(_users);
        _creator = _users.Seed("Creator", "c@x.com");
        _assignee = _users.Seed("Assignee", "a@x.com");
        _outsider = _users.Seed("Outsider", "o@x.com");
        _admin = _users.Seed("Admin", "admin@x.com", role: UserRole.Admin);
        _inactive = _users.Seed("Gone", "g@x.com", active: false);
    }

    private TaskService ServiceFor(User caller) =>
        new(_tasks, _users, _summary, _project, _uow, new FakeCurrentUser(caller.Id, caller.Role), new FixedTimeProvider(FixedTimeProvider.Default));

    private static CreateTaskRequest ValidCreate(int assignee, string? title = "Write tests") =>
        new(title, "  desc  ", TaskItemStatus.ToDo, TaskPriority.High, assignee);

    private static UpdateTaskRequest ValidUpdate(int assignee, string? title = "New title") =>
        new(title, null, TaskItemStatus.InProgress, TaskPriority.Low, assignee);

    private static async Task<ValidationException> Invalid(Func<Task> act) => await Assert.ThrowsAsync<ValidationException>(act);

    // --- Create ---

    [Fact]
    public async Task CreateAsync_ValidRequest_UsesDefaultProjectAndCallerAsCreator()
    {
        // AC-10, AC-11
        var result = await ServiceFor(_creator).CreateAsync(ValidCreate(_assignee.Id));

        var stored = Assert.Single(_tasks.Tasks);
        Assert.Equal(42, stored.ProjectId);
        Assert.Equal(_creator.Id, stored.CreatedByUserId);
        Assert.Equal(_assignee.Id, stored.AssignedToUserId);
        Assert.Equal("desc", stored.Description);
        Assert.Equal(FixedTimeProvider.Default.UtcDateTime, stored.CreatedDate);
        Assert.Equal(1, _project.Calls);
        Assert.Equal(1, _uow.SaveCount);
        Assert.Equal(stored.Id, result.Id);
        Assert.Equal(_creator.Id, result.CreatedBy.Id);
    }

    [Fact]
    public async Task CreateAsync_AssignedToSelf_Succeeds()
    {
        // AC-13
        var result = await ServiceFor(_creator).CreateAsync(ValidCreate(_creator.Id));

        Assert.Equal(_creator.Id, result.AssignedTo.Id);
    }

    [Fact]
    public async Task CreateAsync_MissingAssignee_ThrowsValidationAndPersistsNothing()
    {
        // AC-12
        var ex = await Invalid(() => ServiceFor(_creator).CreateAsync(ValidCreate(9999)));

        Assert.Contains("assignedToUserId", ex.Errors.Keys);
        Assert.Empty(_tasks.Tasks);
        Assert.Equal(0, _uow.SaveCount);
    }

    [Fact]
    public async Task CreateAsync_InactiveAssignee_ThrowsValidationAndPersistsNothing()
    {
        // AC-12
        var ex = await Invalid(() => ServiceFor(_creator).CreateAsync(ValidCreate(_inactive.Id)));

        Assert.Contains("assignedToUserId", ex.Errors.Keys);
        Assert.Empty(_tasks.Tasks);
    }

    [Fact]
    public async Task CreateAsync_NullAssignee_ThrowsValidation()
    {
        var ex = await Invalid(() => ServiceFor(_creator).CreateAsync(new CreateTaskRequest("t", null, TaskItemStatus.ToDo, TaskPriority.Low, null)));

        Assert.Contains("assignedToUserId", ex.Errors.Keys);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_EmptyTitle_ThrowsValidation(string? title)
    {
        // AC-15
        var ex = await Invalid(() => ServiceFor(_creator).CreateAsync(ValidCreate(_assignee.Id, title)));

        Assert.Contains("title", ex.Errors.Keys);
    }

    [Fact]
    public async Task CreateAsync_TitleOver200Chars_ThrowsValidation()
    {
        // AC-15
        var ex = await Invalid(() => ServiceFor(_creator).CreateAsync(ValidCreate(_assignee.Id, new string('x', 201))));

        Assert.Contains("title", ex.Errors.Keys);
    }

    [Fact]
    public async Task CreateAsync_TitleExactly200Chars_Succeeds()
    {
        var result = await ServiceFor(_creator).CreateAsync(ValidCreate(_assignee.Id, new string('x', 200)));

        Assert.Equal(200, result.Title.Length);
    }

    [Fact]
    public async Task CreateAsync_DescriptionOver4000Chars_ThrowsValidation()
    {
        var request = ValidCreate(_assignee.Id) with { Description = new string('d', 4001) };

        var ex = await Invalid(() => ServiceFor(_creator).CreateAsync(request));

        Assert.Contains("description", ex.Errors.Keys);
    }

    [Theory]
    [InlineData(null)]
    [InlineData((TaskItemStatus)0)]
    [InlineData((TaskItemStatus)99)]
    public async Task CreateAsync_InvalidStatus_ThrowsValidation(TaskItemStatus? status)
    {
        // AC-14
        var request = new CreateTaskRequest("t", null, status, TaskPriority.Low, _assignee.Id);

        var ex = await Invalid(() => ServiceFor(_creator).CreateAsync(request));

        Assert.Contains("status", ex.Errors.Keys);
    }

    [Theory]
    [InlineData(null)]
    [InlineData((TaskPriority)0)]
    [InlineData((TaskPriority)99)]
    public async Task CreateAsync_InvalidPriority_ThrowsValidation(TaskPriority? priority)
    {
        // AC-14
        var request = new CreateTaskRequest("t", null, TaskItemStatus.ToDo, priority, _assignee.Id);

        var ex = await Invalid(() => ServiceFor(_creator).CreateAsync(request));

        Assert.Contains("priority", ex.Errors.Keys);
    }

    [Fact]
    public async Task CreateAsync_MultipleInvalidFields_ReportsAllFieldErrorsTogether()
    {
        var ex = await Invalid(() => ServiceFor(_creator).CreateAsync(new CreateTaskRequest("", null, null, null, null)));

        Assert.Equal(["assignedToUserId", "priority", "status", "title"], ex.Errors.Keys.Order().ToArray());
    }

    // --- Get ---

    [Fact]
    public async Task GetAsync_SoftDeletedTask_ThrowsNotFound()
    {
        // AC-16
        var task = _tasks.Seed(_creator.Id, _assignee.Id, deleted: true);

        await Assert.ThrowsAsync<NotFoundException>(() => ServiceFor(_creator).GetAsync(task.Id));
    }

    [Fact]
    public async Task GetAsync_UnknownId_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => ServiceFor(_creator).GetAsync(12345));
    }

    [Fact]
    public async Task GetAsync_AsOutsider_ReportsNoEditOrDeletePermission()
    {
        var task = _tasks.Seed(_creator.Id, _assignee.Id);

        var result = await ServiceFor(_outsider).GetAsync(task.Id);

        Assert.False(result.Permissions.CanEdit);
        Assert.False(result.Permissions.CanDelete);
    }

    [Fact]
    public async Task GetAsync_AsAssignee_CanEditButNotDelete()
    {
        var task = _tasks.Seed(_creator.Id, _assignee.Id);

        var result = await ServiceFor(_assignee).GetAsync(task.Id);

        Assert.True(result.Permissions.CanEdit);
        Assert.False(result.Permissions.CanDelete);
    }

    // --- Update ---

    [Fact]
    public async Task UpdateAsync_ByOutsider_ThrowsForbiddenAndLeavesTaskUnchanged()
    {
        // AC-20
        var task = _tasks.Seed(_creator.Id, _assignee.Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => ServiceFor(_outsider).UpdateAsync(task.Id, ValidUpdate(_assignee.Id)));

        Assert.Equal("Seed", task.Title);
        Assert.Equal(0, _uow.SaveCount);
    }

    [Theory]
    [InlineData("creator")]
    [InlineData("assignee")]
    [InlineData("admin")]
    public async Task UpdateAsync_ByAllowedCaller_UpdatesFieldsAndModifiedDate(string who)
    {
        // AC-17, AC-20
        var caller = who switch { "creator" => _creator, "assignee" => _assignee, _ => _admin };
        var task = _tasks.Seed(_creator.Id, _assignee.Id);

        var result = await ServiceFor(caller).UpdateAsync(task.Id, ValidUpdate(_outsider.Id));

        Assert.Equal("New title", result.Title);
        Assert.Equal(_outsider.Id, result.AssignedTo.Id);
        Assert.Equal(FixedTimeProvider.Default.UtcDateTime, task.ModifiedDate);
        Assert.Equal(_creator.Id, task.CreatedByUserId);
        Assert.Equal(42, task.ProjectId);
        Assert.Equal(1, _uow.SaveCount);
    }

    [Fact]
    public async Task UpdateAsync_SoftDeletedTask_ThrowsNotFound()
    {
        var task = _tasks.Seed(_creator.Id, _assignee.Id, deleted: true);

        await Assert.ThrowsAsync<NotFoundException>(() => ServiceFor(_admin).UpdateAsync(task.Id, ValidUpdate(_assignee.Id)));
    }

    [Fact]
    public async Task UpdateAsync_ReassignToInactiveUser_ThrowsValidation()
    {
        // AC-12
        var task = _tasks.Seed(_creator.Id, _assignee.Id);

        var ex = await Invalid(() => ServiceFor(_creator).UpdateAsync(task.Id, ValidUpdate(_inactive.Id)));

        Assert.Contains("assignedToUserId", ex.Errors.Keys);
        Assert.Equal(_assignee.Id, task.AssignedToUserId);
    }

    [Fact]
    public async Task UpdateAsync_AssigneeUnchangedButNowInactive_Succeeds()
    {
        // Documented in TaskService.ValidateAsync: an unchanged assignee is not re-checked.
        var task = _tasks.Seed(_creator.Id, _inactive.Id);

        var result = await ServiceFor(_creator).UpdateAsync(task.Id, ValidUpdate(_inactive.Id));

        Assert.Equal(_inactive.Id, result.AssignedTo.Id);
    }

    [Fact]
    public async Task UpdateAsync_InvalidTitle_ThrowsValidation()
    {
        // AC-15
        var task = _tasks.Seed(_creator.Id, _assignee.Id);

        var ex = await Invalid(() => ServiceFor(_creator).UpdateAsync(task.Id, ValidUpdate(_assignee.Id, "")));

        Assert.Contains("title", ex.Errors.Keys);
    }

    // --- Status ---

    [Fact]
    public async Task UpdateStatusAsync_ByAssignee_ChangesOnlyStatusAndModifiedDate()
    {
        // AC-18
        var task = _tasks.Seed(_creator.Id, _assignee.Id);

        var result = await ServiceFor(_assignee).UpdateStatusAsync(task.Id, new UpdateTaskStatusRequest(TaskItemStatus.Done));

        Assert.Equal(TaskItemStatus.Done, result.Status);
        Assert.Equal("Seed", task.Title);
        Assert.Equal(TaskPriority.Medium, task.Priority);
        Assert.Equal(_assignee.Id, task.AssignedToUserId);
        Assert.Equal(FixedTimeProvider.Default.UtcDateTime, task.ModifiedDate);
    }

    [Fact]
    public async Task UpdateStatusAsync_ByOutsider_ThrowsForbidden()
    {
        // AC-20
        var task = _tasks.Seed(_creator.Id, _assignee.Id);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            ServiceFor(_outsider).UpdateStatusAsync(task.Id, new UpdateTaskStatusRequest(TaskItemStatus.Done)));

        Assert.Equal(TaskItemStatus.ToDo, task.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData((TaskItemStatus)0)]
    [InlineData((TaskItemStatus)77)]
    public async Task UpdateStatusAsync_InvalidStatus_ThrowsValidation(TaskItemStatus? status)
    {
        // AC-14
        var task = _tasks.Seed(_creator.Id, _assignee.Id);

        var ex = await Invalid(() => ServiceFor(_creator).UpdateStatusAsync(task.Id, new UpdateTaskStatusRequest(status)));

        Assert.Contains("status", ex.Errors.Keys);
    }

    [Fact]
    public async Task UpdateStatusAsync_SoftDeletedTask_ThrowsNotFound()
    {
        var task = _tasks.Seed(_creator.Id, _assignee.Id, deleted: true);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            ServiceFor(_admin).UpdateStatusAsync(task.Id, new UpdateTaskStatusRequest(TaskItemStatus.Done)));
    }

    // --- Delete ---

    [Theory]
    [InlineData("creator")]
    [InlineData("admin")]
    public async Task DeleteAsync_ByCreatorOrAdmin_SoftDeletesTask(string who)
    {
        // AC-19, AC-21
        var caller = who == "creator" ? _creator : _admin;
        var task = _tasks.Seed(_creator.Id, _assignee.Id);

        await ServiceFor(caller).DeleteAsync(task.Id);

        Assert.True(task.IsDeleted);
        Assert.Contains(task, _tasks.Tasks);
        Assert.Equal(1, _uow.SaveCount);
    }

    [Theory]
    [InlineData("assignee")]
    [InlineData("outsider")]
    public async Task DeleteAsync_ByNonCreatorUser_ThrowsForbidden(string who)
    {
        // AC-21
        var caller = who == "assignee" ? _assignee : _outsider;
        var task = _tasks.Seed(_creator.Id, _assignee.Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => ServiceFor(caller).DeleteAsync(task.Id));

        Assert.False(task.IsDeleted);
    }

    [Fact]
    public async Task DeleteAsync_SecondDelete_ThrowsNotFound()
    {
        // AC-19
        var task = _tasks.Seed(_creator.Id, _assignee.Id);
        var service = ServiceFor(_creator);
        await service.DeleteAsync(task.Id);

        await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(task.Id));
    }

    [Fact]
    public async Task DeleteAsync_UnknownId_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => ServiceFor(_admin).DeleteAsync(555));
    }

    // --- Summary ---

    [Fact]
    public async Task GetSummaryAsync_AnyCaller_PassesCallerIdToReader()
    {
        // AC-33
        await ServiceFor(_outsider).GetSummaryAsync();

        Assert.Equal(_outsider.Id, _summary.LastUserId);
    }

    // --- List / query parsing (TaskListQueryParser is internal; exercised through TaskService.ListAsync) ---

    private static TaskListRequest Req(
        string? status = null, string? priority = null, int? assignee = null, bool? me = null, string? projectType = null,
        string? sortBy = null, string? sortDir = null, int? page = null, int? pageSize = null) =>
        new(status, priority, assignee, me, projectType, sortBy, sortDir, page, pageSize);

    [Fact]
    public async Task ListAsync_NoParameters_UsesDefaults()
    {
        await ServiceFor(_creator).ListAsync(Req());

        var q = _tasks.LastQuery!;
        Assert.Null(q.Status);
        Assert.Null(q.Priority);
        Assert.Null(q.AssignedToUserId);
        Assert.Null(q.ProjectType);
        Assert.Equal(TaskSortField.CreatedDate, q.SortBy);
        Assert.Equal(SortDirection.Desc, q.SortDirection);
        Assert.Equal(1, q.Page);
        Assert.Equal(20, q.PageSize);
    }

    [Fact]
    public async Task ListAsync_ValidFiltersCaseInsensitive_ParsedIntoQuery()
    {
        // AC-22, AC-23
        await ServiceFor(_creator).ListAsync(Req(status: "inprogress", priority: " CRITICAL ", assignee: 7, projectType: "nonBillable"));

        var q = _tasks.LastQuery!;
        Assert.Equal(TaskItemStatus.InProgress, q.Status);
        Assert.Equal(TaskPriority.Critical, q.Priority);
        Assert.Equal(7, q.AssignedToUserId);
        Assert.Equal(ProjectType.NonBillable, q.ProjectType);
    }

    [Theory]
    [InlineData("createdDate", "asc", TaskSortField.CreatedDate, SortDirection.Asc)]
    [InlineData("title", "desc", TaskSortField.Title, SortDirection.Desc)]
    [InlineData("priority", "ASC", TaskSortField.Priority, SortDirection.Asc)]
    public async Task ListAsync_ValidSort_ParsedIntoQuery(string by, string dir, TaskSortField field, SortDirection direction)
    {
        // AC-24
        await ServiceFor(_creator).ListAsync(Req(sortBy: by, sortDir: dir));

        Assert.Equal(field, _tasks.LastQuery!.SortBy);
        Assert.Equal(direction, _tasks.LastQuery.SortDirection);
    }

    [Theory]
    [InlineData("status", "Archived")]
    [InlineData("status", "2")]
    [InlineData("status", "To Do")]
    [InlineData("priority", "Urgent")]
    [InlineData("priority", "1")]
    [InlineData("projectType", "Internal")]
    [InlineData("sortBy", "description")]
    [InlineData("sortBy", "1")]
    [InlineData("sortDir", "sideways")]
    public async Task ListAsync_InvalidEnumValue_ThrowsValidationNamingField(string field, string value)
    {
        // AC-25
        var request = field switch
        {
            "status" => Req(status: value),
            "priority" => Req(priority: value),
            "projectType" => Req(projectType: value),
            "sortBy" => Req(sortBy: value),
            _ => Req(sortDir: value),
        };

        var ex = await Invalid(() => ServiceFor(_creator).ListAsync(request));

        Assert.Contains(field, ex.Errors.Keys);
        Assert.Null(_tasks.LastQuery);
    }

    [Theory]
    [InlineData(0, null, "page")]
    [InlineData(-1, null, "page")]
    [InlineData(null, 0, "pageSize")]
    [InlineData(null, 101, "pageSize")]
    [InlineData(null, -5, "pageSize")]
    public async Task ListAsync_PagingOutOfBounds_ThrowsValidation(int? page, int? pageSize, string field)
    {
        // AC-26
        var ex = await Invalid(() => ServiceFor(_creator).ListAsync(Req(page: page, pageSize: pageSize)));

        Assert.Contains(field, ex.Errors.Keys);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 100)]
    public async Task ListAsync_PagingAtBounds_Accepted(int page, int pageSize)
    {
        // AC-26
        await ServiceFor(_creator).ListAsync(Req(page: page, pageSize: pageSize));

        Assert.Equal(page, _tasks.LastQuery!.Page);
        Assert.Equal(pageSize, _tasks.LastQuery.PageSize);
    }

    [Fact]
    public async Task ListAsync_TotalCount45PageSize20_ReportsThreeTotalPages()
    {
        // AC-26
        var result = await ServiceFor(_creator).ListAsync(Req(pageSize: 20));

        Assert.Equal(45, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
    }

    [Fact]
    public async Task ListAsync_AssignedToMe_FiltersByCallerId()
    {
        await ServiceFor(_outsider).ListAsync(Req(me: true));

        Assert.Equal(_outsider.Id, _tasks.LastQuery!.AssignedToUserId);
    }

    [Fact]
    public async Task ListAsync_AssignedToMeFalse_DoesNotFilter()
    {
        await ServiceFor(_outsider).ListAsync(Req(me: false));

        Assert.Null(_tasks.LastQuery!.AssignedToUserId);
    }

    [Fact]
    public async Task ListAsync_AssignedToMeWithAssignedToUserId_ThrowsValidation()
    {
        // AC-25
        var ex = await Invalid(() => ServiceFor(_creator).ListAsync(Req(me: true, assignee: 5)));

        Assert.Contains("assignedToMe", ex.Errors.Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task ListAsync_NonPositiveAssignee_ThrowsValidation(int assignee)
    {
        var ex = await Invalid(() => ServiceFor(_creator).ListAsync(Req(assignee: assignee)));

        Assert.Contains("assignedToUserId", ex.Errors.Keys);
    }

    [Fact]
    public async Task ListAsync_SeveralInvalidParameters_ReportsAllAtOnce()
    {
        var ex = await Invalid(() => ServiceFor(_creator).ListAsync(Req(status: "x", priority: "y", page: 0)));

        Assert.Equal(["page", "priority", "status"], ex.Errors.Keys.Order().ToArray());
    }
}
