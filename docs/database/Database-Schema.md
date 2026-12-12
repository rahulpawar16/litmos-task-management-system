# Database Schema (SQL Server)

> **Amendment (database layer implementation):** enum columns are stored as `tinyint` with stable numeric values
> and `CK_` constraints over those numbers (`Role`, `ProjectType`, `Status`, `Priority`), not as `nvarchar(20)` names as
> tables below show. The API still exposes the names as strings. The authoritative, implemented schema, enum map and
> ER diagram are in [Database-Implementation.md](Database-Implementation.md). Everything else here is unchanged.


Authoritative target schema for the first migration. Types are what EF configurations must produce. `PK` primary key · `FK` foreign key · `NN` NOT NULL · `UQ` unique.

Defaults: `CreatedDate`/`ModifiedDate` = `SYSUTCDATETIME()`; booleans default as listed. Application code also sets the values (via `TimeProvider`) so defaults are a safety net.

## 1. Users

| Column | Type | Null | Default | Notes |
|--------|------|------|---------|-------|
| Id | int IDENTITY(1,1) | NN | | PK `PK_Users` |
| FullName | nvarchar(100) | NN | | |
| Email | nvarchar(256) | NN | | stored trimmed + lower-case; UQ `UX_Users_Email` |
| PasswordHash | nvarchar(512) | NN | | PBKDF2 output (Identity v3 format, base64) |
| Role | nvarchar(20) | NN | `'User'` | `CK_Users_Role CHECK (Role IN ('User','Admin'))` |
| IsActive | bit | NN | 1 | |
| CreatedDate | datetime2(3) | NN | SYSUTCDATETIME() | |

No soft delete on Users (no deletion feature); FKs prevent hard deletion while referenced.

## 2. Projects

| Column | Type | Null | Default | Notes |
|--------|------|------|---------|-------|
| Id | int IDENTITY(1,1) | NN | | PK `PK_Projects` |
| Name | nvarchar(100) | NN | | |
| Description | nvarchar(1000) | **NULL** | | |
| ProjectType | nvarchar(20) | NN | | `CK_Projects_ProjectType CHECK (ProjectType IN ('Billable','NonBillable'))` |
| CreatedDate | datetime2(3) | NN | SYSUTCDATETIME() | |
| ModifiedDate | datetime2(3) | NN | SYSUTCDATETIME() | equals CreatedDate until modified |
| IsDefault | bit | NN | 0 | |
| IsDeleted | bit | NN | 0 | soft delete flag |

Constraints:
- `UX_Projects_IsDefault` — unique filtered index on `(IsDefault) WHERE IsDefault = 1` → at most one default.
- `CK_Projects_Default_NotDeleted` — `CHECK (NOT (IsDefault = 1 AND IsDeleted = 1))`.
- `UX_Projects_Name` — unique on `(Name) WHERE IsDeleted = 0` (future-proofing for more projects; harmless now).

## 3. Tasks

| Column | Type | Null | Default | Notes |
|--------|------|------|---------|-------|
| Id | int IDENTITY(1,1) | NN | | PK `PK_Tasks` |
| ProjectId | int | NN | | FK → Projects(Id), `FK_Tasks_Projects`, NO ACTION |
| Title | nvarchar(200) | NN | | |
| Description | nvarchar(4000) | **NULL** | | |
| Status | nvarchar(20) | NN | | `CK_Tasks_Status CHECK (Status IN ('Backlog','ToDo','InProgress','Done'))` |
| Priority | nvarchar(20) | NN | | `CK_Tasks_Priority CHECK (Priority IN ('Low','Medium','High','Critical'))` |
| AssignedToUserId | int | NN | | FK → Users(Id), `FK_Tasks_AssignedTo`, NO ACTION |
| CreatedByUserId | int | NN | | FK → Users(Id), `FK_Tasks_CreatedBy`, NO ACTION |
| CreatedDate | datetime2(3) | NN | SYSUTCDATETIME() | |
| ModifiedDate | datetime2(3) | NN | SYSUTCDATETIME() | |
| IsDeleted | bit | NN | 0 | soft delete |

The table is named `Tasks` in SQL; the C# type is `TaskItem` with `ToTable("Tasks")`.

## 4. Relationships

| Relationship | Cardinality | FK | On delete |
|--------------|-------------|----|-----------|
| Project → Tasks | 1 : many | Tasks.ProjectId | NO ACTION |
| User → Tasks (assigned) | 1 : many | Tasks.AssignedToUserId | NO ACTION |
| User → Tasks (created) | 1 : many | Tasks.CreatedByUserId | NO ACTION |

Two FKs to Users require explicit EF configuration (`WithMany(u => u.AssignedTasks)` / `CreatedTasks`) to avoid ambiguity. See Entity-Relationships.md.

## 5. Soft-Delete Behaviour

- Deleting a task: `UPDATE Tasks SET IsDeleted = 1, ModifiedDate = @now WHERE Id = @id AND IsDeleted = 0`. Row is retained forever (no purge feature).
- EF global query filter on `TaskItem`: `!IsDeleted` — all LINQ reads/updates automatically exclude deleted rows; `IgnoreQueryFilters()` is not used anywhere in application code.
- Raw SQL (summary) repeats `t.IsDeleted = 0` explicitly.
- Projects use `IsDeleted` for extensibility, but no operation sets it; the default project is protected by CHECK + domain guard.
- Deleted tasks still satisfy FKs, so their users/projects cannot be hard-deleted either.

## 6. Raw SQL for `GET /api/tasks/summary`

One round trip, parameterized (`@userId`, enum names passed as parameters, never concatenated):

```sql
SELECT
  COUNT(*)                                                         AS TotalActive,
  COALESCE(SUM(CASE WHEN t.Status = @sBacklog    THEN 1 ELSE 0 END), 0) AS Backlog,
  COALESCE(SUM(CASE WHEN t.Status = @sToDo       THEN 1 ELSE 0 END), 0) AS ToDo,
  COALESCE(SUM(CASE WHEN t.Status = @sInProgress THEN 1 ELSE 0 END), 0) AS InProgress,
  COALESCE(SUM(CASE WHEN t.Status = @sDone       THEN 1 ELSE 0 END), 0) AS Done,
  COALESCE(SUM(CASE WHEN t.Priority = @pLow      THEN 1 ELSE 0 END), 0) AS Low,
  COALESCE(SUM(CASE WHEN t.Priority = @pMedium   THEN 1 ELSE 0 END), 0) AS Medium,
  COALESCE(SUM(CASE WHEN t.Priority = @pHigh     THEN 1 ELSE 0 END), 0) AS High,
  COALESCE(SUM(CASE WHEN t.Priority = @pCritical THEN 1 ELSE 0 END), 0) AS Critical,
  COALESCE(SUM(CASE WHEN p.ProjectType = @tBillable    THEN 1 ELSE 0 END), 0) AS Billable,
  COALESCE(SUM(CASE WHEN p.ProjectType = @tNonBillable THEN 1 ELSE 0 END), 0) AS NonBillable,
  COALESCE(SUM(CASE WHEN t.AssignedToUserId = @userId  THEN 1 ELSE 0 END), 0) AS AssignedToMe
FROM dbo.Tasks AS t
INNER JOIN dbo.Projects AS p ON p.Id = t.ProjectId
WHERE t.IsDeleted = 0;
```
Aggregate with no GROUP BY always returns exactly one row (zeros when no tasks). Mapped to an unmapped `SummaryRow` record through `Database.SqlQuery<T>`. (Whether `p.IsDeleted` is also filtered is left out intentionally: tasks of a soft-deleted project are not defined behaviour today because no such state can occur.)

## 7. Migration Plan
1. `InitialCreate` — three tables, constraints, indexes (reviewed as SQL via `dotnet ef migrations script` before approval).
2. Seeding is **not** in migrations (see Database-Architecture.md §3).
3. Subsequent changes: one migration per change, named for intent, reviewed, no edits to applied migrations.
