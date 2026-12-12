---
paths:
  - "src/backend/TaskManagement.Infrastructure/Persistence/**"
  - "docs/database/**"
---

# SQL Server rules

Reference: `docs/database/Database-Schema.md`, `Indexing-Strategy.md`.

- SQL Server with **Windows authentication** locally (`Integrated Security=true`). No SQL logins or passwords in the repo. Connection string comes from configuration (`ConnectionStrings:Default`).
- Types: `int IDENTITY` keys, `nvarchar(n)` with explicit lengths, `datetime2(3)` UTC with `SYSUTCDATETIME()` defaults, `bit` flags with defaults. Nullable only where the schema says (`Projects.Description`, `Tasks.Description`).
- Names: tables plural PascalCase; constraints `PK_Table`, `FK_Table_Ref`, `UX_Table_Column`, `IX_Table_Columns`, `CK_Table_Rule`.
- Integrity lives in the DB: FKs (`NO ACTION`), unique email, filtered unique index on `Projects(IsDefault) WHERE IsDefault = 1`, `CK_Projects_Default_NotDeleted`, enum CHECK constraints.
- Indexes: only those in `Indexing-Strategy.md`; filtered `WHERE IsDeleted = 0`. Adding/removing an index = a migration with a plan comparison saved to `docs/reviews/`.
- Every query against `Tasks` excludes soft-deleted rows (EF filter, or explicit `IsDeleted = 0` in raw SQL).
- Parameterize everything. No dynamic SQL, no `EXEC(@sql)`, no string-built SQL.
- Destructive operations (drop database/table, truncate, delete without WHERE, `ef database drop`) need explicit user approval; never run against anything but a throw-away test database without it.
- Integration tests use `TaskManagement_Test_<guid>` databases and drop them afterwards; never touch the development database from tests.
- Exactly one default project: guaranteed by index + seeding + health check; never change `ProjectType` of the default project via code paths; do not add project CRUD.
