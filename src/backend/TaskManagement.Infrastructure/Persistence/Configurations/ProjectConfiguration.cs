using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Infrastructure.Persistence.Configurations;

internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    /// <summary>Name of the trigger created by migration AddDefaultProjectProtectionTrigger.</summary>
    public const string ProtectDefaultTrigger = "TR_Projects_ProtectDefault";

    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("Projects", t =>
        {
            t.HasCheckConstraint("CK_Projects_ProjectType", EnumConstraints.InSet<ProjectType>(nameof(Project.ProjectType)));
            // The default project must never be soft-deleted.
            t.HasCheckConstraint("CK_Projects_Default_NotDeleted", "NOT ([IsDefault] = 1 AND [IsDeleted] = 1)");
            // Tells EF a trigger exists so it does not use OUTPUT-clause inserts/updates (not allowed with triggers).
            t.HasTrigger(ProtectDefaultTrigger);
        });

        builder.HasKey(p => p.Id).HasName("PK_Projects");

        builder.Property(p => p.Name).HasMaxLength(Project.NameMaxLength).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(Project.DescriptionMaxLength);

        builder.Property(p => p.ProjectType)
            .HasConversion<byte>()
            .HasColumnType("tinyint")
            .IsRequired();

        builder.Property(p => p.IsDefault).HasDefaultValue(false).ValueGeneratedNever();
        builder.Property(p => p.IsDeleted).HasDefaultValue(false).ValueGeneratedNever();

        builder.Property(p => p.CreatedDate).HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()").ValueGeneratedNever();
        builder.Property(p => p.ModifiedDate).HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()").ValueGeneratedNever();

        // At most one default project; the database rejects a second one regardless of code path.
        builder.HasIndex(p => p.IsDefault)
            .IsUnique()
            .HasFilter("[IsDefault] = 1")
            .HasDatabaseName("UX_Projects_IsDefault");

        // Names are unique among live projects (future-proofing; only the default project exists today).
        builder.HasIndex(p => p.Name)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_Projects_Name");

        builder.HasQueryFilter(p => !p.IsDeleted);
    }
}
