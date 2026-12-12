using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDefaultProjectProtectionTrigger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // EF cannot model triggers. This guards the default project against physical deletion and against
            // losing its IsDefault flag (a second layer behind the domain guard, CK_Projects_Default_NotDeleted
            // and the unique filtered index). Hand-written on purpose; the model only declares HasTrigger.
            migrationBuilder.Sql(@"
CREATE TRIGGER [TR_Projects_ProtectDefault] ON [Projects]
AFTER UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted d WHERE d.[IsDefault] = 1
               AND NOT EXISTS (SELECT 1 FROM inserted i WHERE i.[Id] = d.[Id] AND i.[IsDefault] = 1))
    BEGIN
        THROW 50001, 'The default project cannot be deleted or un-defaulted.', 1;
    END
END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER [TR_Projects_ProtectDefault];");
        }
    }
}
