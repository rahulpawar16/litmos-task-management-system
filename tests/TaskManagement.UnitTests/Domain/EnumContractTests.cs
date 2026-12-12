using TaskManagement.Domain.Enums;

namespace TaskManagement.UnitTests.Domain;

/// <summary>
/// Guards the approved enum values and their STABLE numeric storage values (tinyint column + CHECK constraints).
/// If one of these fails, a persisted-data contract is being broken: add a migration instead of renumbering.
/// </summary>
public class EnumContractTests
{
    [Fact]
    public void TaskItemStatus_HasApprovedNamesAndStableNumbers() =>
        Assert.Equal(
            [("Backlog", 1), ("ToDo", 2), ("InProgress", 3), ("Done", 4)],
            Pairs<TaskItemStatus>());

    [Fact]
    public void TaskPriority_IsOrderedByAscendingSeverityWithStableNumbers() =>
        Assert.Equal(
            [("Low", 1), ("Medium", 2), ("High", 3), ("Critical", 4)],
            Pairs<TaskPriority>());

    [Fact]
    public void ProjectType_HasBillableAndNonBillableWithStableNumbers() =>
        Assert.Equal([("Billable", 1), ("NonBillable", 2)], Pairs<ProjectType>());

    [Fact]
    public void UserRole_HasUserAndAdminWithStableNumbers() =>
        Assert.Equal([("User", 1), ("Admin", 2)], Pairs<UserRole>());

    private static (string Name, int Value)[] Pairs<TEnum>() where TEnum : struct, Enum =>
        [.. Enum.GetValues<TEnum>().Select(v => (v.ToString(), Convert.ToInt32(v)))];
}
