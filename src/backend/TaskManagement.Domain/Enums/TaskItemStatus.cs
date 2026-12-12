namespace TaskManagement.Domain.Enums;

/// <summary>Task workflow status. Persisted and exposed as the member name (string).</summary>
public enum TaskItemStatus
{
    Backlog,
    ToDo,
    InProgress,
    Done,
}
