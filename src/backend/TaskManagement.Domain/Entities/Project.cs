using TaskManagement.Domain.Enums;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.Domain.Entities;

/// <summary>
/// A project. Exactly one default project exists (created by seeding); every task belongs to it. There is no
/// project-management feature: the only factory is <see cref="CreateDefault"/> and the default project can
/// never be deleted or un-defaulted through the domain.
/// </summary>
public class Project
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 1000;

    private Project()
    {
    }

    public int Id { get; private set; }

    public string Name { get; private set; } = null!;

    public string? Description { get; private set; }

    public ProjectType ProjectType { get; private set; }

    public bool IsDefault { get; private set; }

    public DateTime CreatedDate { get; private set; }

    public DateTime ModifiedDate { get; private set; }

    public bool IsDeleted { get; private set; }

    public ICollection<TaskItem> Tasks { get; } = [];

    public static Project CreateDefault(string name, string? description, ProjectType projectType, DateTime nowUtc)
    {
        var trimmedName = (name ?? string.Empty).Trim();
        if (trimmedName.Length is 0 or > NameMaxLength)
        {
            throw new DomainRuleException($"Project name is required and must be at most {NameMaxLength} characters.");
        }

        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (trimmedDescription is { Length: > DescriptionMaxLength })
        {
            throw new DomainRuleException($"Project description must be at most {DescriptionMaxLength} characters.");
        }

        if (!Enum.IsDefined(projectType))
        {
            throw new DomainRuleException("Project type is not a valid value.");
        }

        return new Project
        {
            Name = trimmedName,
            Description = trimmedDescription,
            ProjectType = projectType,
            IsDefault = true,
            IsDeleted = false,
            CreatedDate = nowUtc,
            ModifiedDate = nowUtc,
        };
    }

    /// <summary>Soft-deletes the project. Always refused for the default project.</summary>
    public void MarkDeleted(DateTime nowUtc)
    {
        if (IsDefault)
        {
            throw new DomainRuleException("The default project cannot be deleted.");
        }

        IsDeleted = true;
        ModifiedDate = nowUtc;
    }
}
