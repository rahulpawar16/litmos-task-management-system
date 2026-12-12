# Indexing Strategy

Principle: index what the approved queries need, nothing speculative. Review with real plans (`SET STATISTICS IO`) once seeded with ~10k tasks; add/remove by migration.

## Indexes

| Table | Index | Columns | Type / filter | Serves |
|-------|-------|---------|---------------|--------|
| Users | `PK_Users` | Id | clustered | PK lookups, JWT active check on every request |
| Users | `UX_Users_Email` | Email | unique | login, duplicate-email check |
| Projects | `PK_Projects` | Id | clustered | |
| Projects | `UX_Projects_IsDefault` | IsDefault | unique, `WHERE IsDefault = 1` | at-most-one default; default-project lookup |
| Projects | `UX_Projects_Name` | Name | unique, `WHERE IsDeleted = 0` | future uniqueness |
| Tasks | `PK_Tasks` | Id | clustered | get by id, update, delete |
| Tasks | `IX_Tasks_Active_CreatedDate` | CreatedDate DESC, Id DESC | nonclustered, `WHERE IsDeleted = 0`, INCLUDE (Status, Priority, AssignedToUserId, ProjectId) | default list order/paging, covers summary scan |
| Tasks | `IX_Tasks_Active_AssignedTo` | AssignedToUserId, Status | nonclustered, `WHERE IsDeleted = 0` | filter by assignee, "assigned to me", FK support |
| Tasks | `IX_Tasks_Active_Status` | Status, CreatedDate DESC | nonclustered, `WHERE IsDeleted = 0` | status filter |
| Tasks | `IX_Tasks_ProjectId` | ProjectId | nonclustered | FK support, project-type join |
| Tasks | `IX_Tasks_CreatedByUserId` | CreatedByUserId | nonclustered | FK support (delete checks, permission lookups) |

Priority and title sorts are served by scanning the filtered set and sorting; with the enum-as-string design priority needs a CASE sort key that cannot use an index. Deliberately **not** indexed now (low selectivity, 4 values; title sorts on thousands of rows are cheap). Revisit with a persisted computed `PrioritySort` column if measurements show a problem (NFR-PERF-01 target: p95 < 300 ms at 10k tasks).

## Why Filtered Indexes
The active set (`IsDeleted = 0`) is the overwhelming majority of queries; filtered indexes stay smaller and ignore deleted rows. Queries must therefore always contain the literal-compatible predicate `IsDeleted = 0` — guaranteed by EF's global query filter and the explicit predicate in the raw SQL. (Parameterized predicates on the filter column can prevent filtered-index use; the filter is a constant in both.)

## Unique Constraints Summary
- `Users.Email` (case-insensitive by normalization)
- `Projects.IsDefault = 1` (at most one default)
- `Projects.Name` among non-deleted

## Foreign-Key Index Coverage
Every FK column is indexed: `ProjectId`, `AssignedToUserId` (via composite), `CreatedByUserId`.

## Maintenance and Review
- Weekly-scale maintenance is out of scope; SQL Server auto-stats suffice.
- Index changes only via migrations with a plan comparison recorded in `docs/reviews/`.
- Anticipated future: keyset pagination on `(CreatedDate, Id)` uses the same index without change.
