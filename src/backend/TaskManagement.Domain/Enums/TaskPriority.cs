namespace TaskManagement.Domain.Enums;

/// <summary>
/// Task priority. Numeric values are a STABLE CONTRACT (tinyint column, ascending severity, so ordering by the
/// stored value orders by severity). Never renumber; only append. Zero is intentionally unused.
/// </summary>
public enum TaskPriority : byte
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4,
}
