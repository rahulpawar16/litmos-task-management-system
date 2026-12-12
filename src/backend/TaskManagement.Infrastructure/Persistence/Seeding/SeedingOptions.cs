using System.ComponentModel.DataAnnotations;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Infrastructure.Persistence.Seeding;

/// <summary>Settings of the single default project ("DefaultProject" section). Used only when the project is first created.</summary>
public sealed class DefaultProjectOptions
{
    public const string SectionName = "DefaultProject";

    [Required]
    [MaxLength(100)]
    public string Name { get; init; } = "Default Project";

    [MaxLength(1000)]
    public string? Description { get; init; } = "Main project for all task management activities.";

    /// <summary>Billable (default) or NonBillable. Never overwrites an existing default project.</summary>
    public ProjectType ProjectType { get; init; } = ProjectType.Billable;
}

/// <summary>
/// Optional first-administrator bootstrap ("Bootstrap" section). The password is a SECRET: supply it through
/// user-secrets or an environment variable (Bootstrap__AdminPassword). An admin is created only if none exists.
/// </summary>
public sealed class BootstrapAdminOptions
{
    public const string SectionName = "Bootstrap";

    public string? AdminFullName { get; init; } = "Administrator";

    public string? AdminEmail { get; init; }

    public string? AdminPassword { get; init; }
}

/// <summary>Development-only demo data settings ("Seed" section).</summary>
public sealed class DemoSeedOptions
{
    public const string SectionName = "Seed";

    /// <summary>
    /// Optional shared password for all demo users (a SECRET: user-secrets/environment only).
    /// When empty, a random password is generated per user and written to <see cref="CredentialsFile"/>.
    /// </summary>
    public string? DemoUserPassword { get; init; }

    /// <summary>Git-ignored file receiving generated demo credentials (relative to the working directory).</summary>
    public string CredentialsFile { get; init; } = ".local/dev-seed-credentials.txt";
}
