# Database Implementation (EF Core Code First, SQL Server)

What is actually implemented and verified. Design intent: [Database-Schema.md](Database-Schema.md), [Indexing-Strategy.md](Indexing-Strategy.md). Generated DDL for review: [InitialCreate.sql](InitialCreate.sql).

## Entity relationships

```mermaid
erDiagram
    Projects ||--o{ Tasks : "ProjectId (FK_Tasks_Projects)"
    Users ||--o{ Tasks : "AssignedToUserId (FK_Tasks_Users_AssignedTo)"
    Users ||--o{ Tasks : "CreatedByUserId (FK_Tasks_Users_CreatedBy)"
    Users { int Id PK  nvarchar100 FullName  nvarchar256 Email UK  nvarchar512 PasswordHash  tinyint Role  bit IsActive  datetime2 CreatedDate }
    Projects { int Id PK  nvarchar100 Name  nvarchar1000 Description  tinyint ProjectType  bit IsDefault  datetime2 CreatedDate  datetime2 ModifiedDate  bit IsDeleted }
    Tasks { int Id PK  int ProjectId FK  nvarchar200 Title  nvarchar4000 Description  tinyint Status  tinyint Priority  int AssignedToUserId FK  int CreatedByUserId FK  datetime2 CreatedDate  datetime2 ModifiedDate  bit IsDeleted }
```

All three foreign keys are `ON DELETE NO ACTION` (EF `Restrict`): nothing cascades, so history survives. Entities live in `TaskManagement.Domain/Entities` (`User`, `Project`, `TaskItem`), mappings in `Infrastructure/Persistence/Configurations`, one class per entity.

## Enum mapping (stable contract)

Stored as `tinyint`; the API exposes the member **names**. `0` is deliberately unused. Never renumber or reuse a value: append new ones with a migration that extends the CHECK constraint. `EnumContractTests` fails if a value changes.

| Enum | Values (name = number) | Column / constraint |
|------|------------------------|---------------------|
| `TaskItemStatus` | Backlog = 1, ToDo = 2, InProgress = 3, Done = 4 | `Tasks.Status`, `CK_Tasks_Status` |
| `TaskPriority` | Low = 1, Medium = 2, High = 3, Critical = 4 (ascending severity, so `ORDER BY Priority` sorts by severity) | `Tasks.Priority`, `CK_Tasks_Priority` |
| `ProjectType` | Billable = 1, NonBillable = 2 | `Projects.ProjectType`, `CK_Projects_ProjectType` |
| `UserRole` | User = 1, Admin = 2 | `Users.Role`, `CK_Users_Role` |

Constraint SQL is generated from the enum itself (`EnumConstraints.InSet<T>`), so code and database cannot drift.

## Constraints and indexes

| Rule | Mechanism |
|------|-----------|
| Unique email (stored trimmed + lower-case) | `UX_Users_Email` |
| Required fields, max lengths | NOT NULL + `HasMaxLength` (title 200, description 4000, name 100, email 256) |
| Non-blank title | `CK_Tasks_Title_NotBlank` + domain check |
| Task needs project, assignee, creator | NOT NULL FKs |
| Valid enum values | four `CK_` constraints above |
| At most one default project | filtered unique index `UX_Projects_IsDefault WHERE IsDefault = 1` |
| Default project never soft-deleted | `CK_Projects_Default_NotDeleted` + domain guard |
| Default project never deleted / un-defaulted | trigger `TR_Projects_ProtectDefault` (migration 2, hand-written: EF cannot model triggers), FK from tasks, `DbContext` refuses physical deletes |
| Live-project names unique | `UX_Projects_Name WHERE IsDeleted = 0` |
| Task list/filter performance | filtered indexes `IX_Tasks_Active_*` (`WHERE IsDeleted = 0`); FK indexes `IX_Tasks_ProjectId`, `IX_Tasks_CreatedByUserId` |

Defaults: `IsActive = 1`, `IsDeleted = 0`, `IsDefault = 0`, dates `SYSUTCDATETIME()` (EF always writes explicit values).

## Default project

Created only by `ReferenceDataSeeder` (`--seed`), never at request time, never by id. Resolved with `IsDefault = 1 AND IsDeleted = 0` (`DefaultProjectProvider`, 5-minute id cache). Name, description and type come from the `DefaultProject` configuration section (defaults: "Default Project", Billable). Seeding is idempotent: an existing default project is never modified, and a concurrent-seed race is absorbed by the unique index. No project CRUD exists; the schema (Projects table, `Tasks.ProjectId`) stays ready for future expansion.

## Soft delete and deactivation

- **Tasks:** `TaskItem.SoftDelete` sets `IsDeleted` and `ModifiedDate`. Global query filters hide deleted tasks and projects. `IgnoreQueryFilters()` is used only inside the seeders.
- **Physical delete is blocked:** `SaveChanges` throws `DomainRuleException` when a `TaskItem`, `Project` or `User` is marked Deleted.
- **Users:** `IsActive = false` (`User.Deactivate`); rows are never removed, so assignment and authorship history is preserved.

## Raw SQL summary preparation (`GET /api/tasks/summary`)

Raw SQL bypasses EF global query filters, so the query must state `IsDeleted = 0` itself (the supporting indexes are filtered on it). Parameterized, through `Database.SqlQuery<T>` (no Dapper):

```sql
SELECT t.Status, t.Priority, p.ProjectType, COUNT(*) AS Count
FROM Tasks t
JOIN Projects p ON p.Id = t.ProjectId
WHERE t.IsDeleted = 0 AND p.IsDeleted = 0
GROUP BY t.Status, t.Priority, p.ProjectType;
```

The query returns the numeric values above; the reader maps them to enum names. Verified against the seeded database (counts sum to the 12 active tasks; the soft-deleted one is excluded).

## Migrations

| Migration | Content |
|-----------|---------|
| `20261212113647_InitialCreate` | Generated: tables, FKs, CHECKs, unique and filtered indexes |
| `20261212113800_AddDefaultProjectProtectionTrigger` | Hand-written `Up`/`Down`: creates/drops `TR_Projects_ProtectDefault` (EF cannot generate triggers; the model only declares `HasTrigger`) |

Commands (from the repository root; migrating and seeding are explicit, never automatic at app start):

```powershell
dotnet tool restore
dotnet ef migrations script --project src/backend/TaskManagement.Infrastructure --startup-project src/backend/TaskManagement.Api   # review SQL
dotnet run --project src/backend/TaskManagement.Api -- --migrate                  # creates/updates the database (approval required)
dotnet run --project src/backend/TaskManagement.Api -- --seed                     # default project (+ optional bootstrap admin)
dotnet run --project src/backend/TaskManagement.Api -- --seed --demo              # + demo users/tasks (Development only)
```

`ASPNETCORE_ENVIRONMENT=Development` selects the dev connection string (`.\SQLEXPRESS2022`, database `TaskManagement_Dev`, Windows authentication). Notes: classic `sqlcmd` needs `-I` to query tables with filtered indexes; `InvariantGlobalization` must stay off (SqlClient does not support it).
