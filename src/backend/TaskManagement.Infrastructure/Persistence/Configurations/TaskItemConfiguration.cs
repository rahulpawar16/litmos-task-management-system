using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Infrastructure.Persistence.Configurations;

internal sealed class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    private const string Active = "[IsDeleted] = 0";

    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ToTable("Tasks", t =>
        {
            t.HasCheckConstraint("CK_Tasks_Status", EnumConstraints.InSet<TaskItemStatus>(nameof(TaskItem.Status)));
            t.HasCheckConstraint("CK_Tasks_Priority", EnumConstraints.InSet<TaskPriority>(nameof(TaskItem.Priority)));
            t.HasCheckConstraint("CK_Tasks_Title_NotBlank", "LEN(LTRIM(RTRIM([Title]))) > 0");
        });

        builder.HasKey(t => t.Id).HasName("PK_Tasks");

        builder.Property(t => t.Title).HasMaxLength(TaskItem.TitleMaxLength).IsRequired();
        builder.Property(t => t.Description).HasMaxLength(TaskItem.DescriptionMaxLength);

        builder.Property(t => t.Status).HasConversion<byte>().HasColumnType("tinyint").IsRequired();
        builder.Property(t => t.Priority).HasConversion<byte>().HasColumnType("tinyint").IsRequired();

        builder.Property(t => t.ProjectId).IsRequired();
        builder.Property(t => t.AssignedToUserId).IsRequired();
        builder.Property(t => t.CreatedByUserId).IsRequired();

        builder.Property(t => t.IsDeleted).HasDefaultValue(false).ValueGeneratedNever();
        builder.Property(t => t.CreatedDate).HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()").ValueGeneratedNever();
        builder.Property(t => t.ModifiedDate).HasColumnType("datetime2(3)").HasDefaultValueSql("SYSUTCDATETIME()").ValueGeneratedNever();

        // --- Relationships: explicit FKs, never cascade (history is preserved) ---
        builder.HasOne(t => t.Project)
            .WithMany(p => p.Tasks)
            .HasForeignKey(t => t.ProjectId)
            .HasConstraintName("FK_Tasks_Projects")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.AssignedTo)
            .WithMany(u => u.AssignedTasks)
            .HasForeignKey(t => t.AssignedToUserId)
            .HasConstraintName("FK_Tasks_Users_AssignedTo")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.CreatedBy)
            .WithMany(u => u.CreatedTasks)
            .HasForeignKey(t => t.CreatedByUserId)
            .HasConstraintName("FK_Tasks_Users_CreatedBy")
            .OnDelete(DeleteBehavior.Restrict);

        // --- Indexes: filtered to live rows (IsDeleted = 0); see docs/database/Indexing-Strategy.md ---
        builder.HasIndex(t => new { t.CreatedDate, t.Id })
            .IsDescending(true, true)
            .IncludeProperties(t => new { t.Status, t.Priority, t.AssignedToUserId, t.ProjectId })
            .HasFilter(Active)
            .HasDatabaseName("IX_Tasks_Active_CreatedDate");

        builder.HasIndex(t => new { t.AssignedToUserId, t.Status })
            .HasFilter(Active)
            .HasDatabaseName("IX_Tasks_Active_AssignedTo");

        builder.HasIndex(t => new { t.Status, t.CreatedDate })
            .HasFilter(Active)
            .HasDatabaseName("IX_Tasks_Active_Status");

        builder.HasIndex(t => new { t.Priority, t.CreatedDate })
            .HasFilter(Active)
            .HasDatabaseName("IX_Tasks_Active_Priority");

        // FK support indexes (unfiltered: they also serve restrict checks against soft-deleted rows).
        builder.HasIndex(t => t.ProjectId).HasDatabaseName("IX_Tasks_ProjectId");
        builder.HasIndex(t => t.CreatedByUserId).HasDatabaseName("IX_Tasks_CreatedByUserId");

        builder.HasQueryFilter(t => !t.IsDeleted);
    }
}
