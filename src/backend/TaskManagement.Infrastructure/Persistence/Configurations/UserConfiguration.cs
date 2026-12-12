using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;

namespace TaskManagement.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", t =>
            t.HasCheckConstraint("CK_Users_Role", EnumConstraints.InSet<UserRole>(nameof(User.Role))));

        builder.HasKey(u => u.Id).HasName("PK_Users");

        builder.Property(u => u.FullName).HasMaxLength(User.FullNameMaxLength).IsRequired();

        // Stored trimmed + lower-cased by the domain, so a plain unique index is case-insensitive in practice.
        builder.Property(u => u.Email).HasMaxLength(User.EmailMaxLength).IsRequired();
        builder.HasIndex(u => u.Email).IsUnique().HasDatabaseName("UX_Users_Email");

        builder.Property(u => u.PasswordHash).HasMaxLength(User.PasswordHashMaxLength).IsRequired();

        builder.Property(u => u.Role)
            .HasConversion<byte>()
            .HasColumnType("tinyint")
            .HasDefaultValue(UserRole.User)
            .ValueGeneratedNever()
            .IsRequired();

        // DB defaults exist for raw inserts; EF always writes the CLR value (ValueGeneratedNever) so `false` is never swallowed.
        builder.Property(u => u.IsActive).HasDefaultValue(true).ValueGeneratedNever();

        builder.Property(u => u.CreatedDate)
            .HasColumnType("datetime2(3)")
            .HasDefaultValueSql("SYSUTCDATETIME()")
            .ValueGeneratedNever();
    }
}
