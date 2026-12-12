using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Enums;
using TaskManagement.UnitTests.Application.Fakes;

namespace TaskManagement.UnitTests.Application;

public class TaskPermissionsTests
{
    private const int Creator = 1;
    private const int Assignee = 2;
    private const int Outsider = 3;

    [Theory]
    [InlineData(Creator, UserRole.User, true)]
    [InlineData(Assignee, UserRole.User, true)]
    [InlineData(Outsider, UserRole.User, false)]
    [InlineData(Outsider, UserRole.Admin, true)]
    public void CanEdit_ByCallerRole_FollowsCreatorAssigneeAdminRule(int callerId, UserRole role, bool expected)
    {
        // AC-20
        Assert.Equal(expected, TaskPermissions.CanEdit(new FakeCurrentUser(callerId, role), Creator, Assignee));
    }

    [Theory]
    [InlineData(Creator, UserRole.User, true)]
    [InlineData(Assignee, UserRole.User, false)]
    [InlineData(Outsider, UserRole.User, false)]
    [InlineData(Outsider, UserRole.Admin, true)]
    public void CanDelete_ByCallerRole_FollowsCreatorOrAdminRule(int callerId, UserRole role, bool expected)
    {
        // AC-21
        Assert.Equal(expected, TaskPermissions.CanDelete(new FakeCurrentUser(callerId, role), Creator));
    }
}
