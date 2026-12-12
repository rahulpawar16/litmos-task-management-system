using TaskManagement.Domain.Enums;

namespace TaskManagement.UnitTests.Domain;

/// <summary>Guards the approved enum values (PRD C1/Q1): they are persisted and exposed as strings.</summary>
public class EnumContractTests
{
    [Fact]
    public void TaskItemStatus_HasApprovedValuesInOrder() =>
        Assert.Equal(["Backlog", "ToDo", "InProgress", "Done"], Enum.GetNames<TaskItemStatus>());

    [Fact]
    public void TaskPriority_IsOrderedByAscendingSeverity() =>
        Assert.Equal(["Low", "Medium", "High", "Critical"], Enum.GetNames<TaskPriority>());

    [Fact]
    public void ProjectType_HasBillableAndNonBillable() =>
        Assert.Equal(["Billable", "NonBillable"], Enum.GetNames<ProjectType>());

    [Fact]
    public void UserRole_HasUserAndAdmin() =>
        Assert.Equal(["User", "Admin"], Enum.GetNames<UserRole>());
}
