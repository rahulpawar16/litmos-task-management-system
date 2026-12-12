---
name: efcore-entity-migration
description: Add or change an EF Core entity configuration and create a reviewed Code First migration for SQL Server (constraints, indexes, soft-delete filter, default project seed rules). Use for any schema change. Creating a migration needs approval; applying it always needs explicit user approval.
---

# EF Core entity and migration

Inputs: change description, `docs/database/Database-Schema.md`, `Indexing-Strategy.md`.

## Steps
1. **Design check:** does the change fit the approved schema? If not, propose a docs update and get approval before coding.
2. **Domain** change (if any) is made by `backend-developer`; confirm it exists.
3. **Configuration:** edit/create `Persistence/Configurations/<Entity>Configuration.cs`: lengths, nullability, defaults (`SYSUTCDATETIME()`), string enum conversion + CHECK, FK `Restrict`, indexes (names `IX_/UX_`), filtered indexes `HasFilter("[IsDeleted] = 0")`, query filter on `TaskItem` only.
4. **Build:** `dotnet build TaskManagement.sln`.
5. **Create migration (needs user approval first):**
   `dotnet ef migrations add <IntentName> --project src/backend/TaskManagement.Infrastructure --startup-project src/backend/TaskManagement.Api`
6. **Review:** `dotnet ef migrations script <from> <to> ...`; check constraints, indexes, filters, no data loss, no hard-coded default project id. Summarise the SQL for the user.
7. **Stop. Do not apply.** Report "migration created, NOT APPLIED". Applying (`-- --migrate`) and seeding (`-- --seed`) happen only after the user approves; only a throw-away test DB may be created by tests.
8. **Default project:** seeding lives in `Seeding/ReferenceDataSeeder`, idempotent, config-driven `ProjectType`; never in a migration.

## Never
Edit/remove an applied migration, run `ef database drop`, use Dapper, hand-edit the snapshot, or run `sqlcmd` against a real database.

## Raw SQL (summary only)
`Database.SqlQuery<SummaryRow>` with parameters, `IsDeleted = 0`, join `Projects`; SQL text in `Database-Schema.md` §6.
