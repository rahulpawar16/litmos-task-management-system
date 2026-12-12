using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.UnitTests.Domain;

public class EntityRulesTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void User_Create_NormalisesEmail_AndAlwaysCreatesStandardActiveUser()
    {
        var user = User.Create("  Ann  ", "  ANN@Example.COM ", "hash", Now);

        Assert.Equal("Ann", user.FullName);
        Assert.Equal("ann@example.com", user.Email);
        Assert.Equal(UserRole.User, user.Role);
        Assert.True(user.IsActive);
    }

    [Fact]
    public void User_Deactivate_KeepsAccountAndFlipsFlag()
    {
        var user = User.Create("Ann", "ann@example.com", "hash", Now);
        user.Deactivate();
        Assert.False(user.IsActive);
    }

    [Theory]
    [InlineData("", "a@b.c")]
    [InlineData("Ann", "not-an-email")]
    public void User_Create_RejectsInvalidInput(string name, string email) =>
        Assert.Throws<DomainRuleException>(() => User.Create(name, email, "hash", Now));

    [Fact]
    public void DefaultProject_IsDefault_AndCannotBeDeleted()
    {
        var project = Project.CreateDefault("Default Project", null, ProjectType.NonBillable, Now);

        Assert.True(project.IsDefault);
        Assert.False(project.IsDeleted);
        Assert.Equal(ProjectType.NonBillable, project.ProjectType);
        Assert.Throws<DomainRuleException>(() => project.MarkDeleted(Now));
        Assert.False(project.IsDeleted);
    }

    [Fact]
    public void Task_SoftDelete_SetsFlagAndModifiedDate_AndBlocksFurtherEdits()
    {
        var task = TaskItem.Create(1, "Write docs", null, TaskItemStatus.ToDo, TaskPriority.Low, 2, 2, Now);
        var later = Now.AddHours(1);

        task.SoftDelete(later);

        Assert.True(task.IsDeleted);
        Assert.Equal(later, task.ModifiedDate);
        Assert.Throws<DomainRuleException>(() => task.ChangeStatus(TaskItemStatus.Done, later));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Task_Create_RequiresTitle(string title) =>
        Assert.Throws<DomainRuleException>(() => TaskItem.Create(1, title, null, TaskItemStatus.ToDo, TaskPriority.Low, 2, 2, Now));

    [Fact]
    public void Task_Create_RejectsUndefinedEnumsAndMissingReferences()
    {
        Assert.Throws<DomainRuleException>(() => TaskItem.Create(1, "t", null, (TaskItemStatus)99, TaskPriority.Low, 2, 2, Now));
        Assert.Throws<DomainRuleException>(() => TaskItem.Create(1, "t", null, TaskItemStatus.ToDo, (TaskPriority)0, 2, 2, Now));
        Assert.Throws<DomainRuleException>(() => TaskItem.Create(0, "t", null, TaskItemStatus.ToDo, TaskPriority.Low, 2, 2, Now));
        Assert.Throws<DomainRuleException>(() => TaskItem.Create(1, "t", null, TaskItemStatus.ToDo, TaskPriority.Low, 0, 2, Now));
    }
}
