namespace TaskManagement.Domain.Enums;

/// <summary>
/// Billing classification of a project; a task inherits it from its project. Numeric values are a STABLE
/// CONTRACT (tinyint column); never renumber, only append. Zero is intentionally unused.
/// </summary>
public enum ProjectType : byte
{
    Billable = 1,
    NonBillable = 2,
}
