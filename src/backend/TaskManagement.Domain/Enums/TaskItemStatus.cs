namespace TaskManagement.Domain.Enums;

/// <summary>
/// Task workflow status. The numeric values are a STABLE CONTRACT: they are stored as tinyint in SQL Server and
/// referenced by CHECK constraints and raw SQL. Never renumber or reuse a value; only append new ones.
/// The API exposes the member names (strings). Zero is intentionally unused so an uninitialised value is invalid.
/// </summary>
public enum TaskItemStatus : byte
{
    Backlog = 1,
    ToDo = 2,
    InProgress = 3,
    Done = 4,
}
