---
paths:
  - "src/backend/TaskManagement.Infrastructure/**"
  - "src/backend/TaskManagement.Domain/**"
---

# Entity Framework Core rules

Reference: `docs/database/Database-Schema.md`, `docs/architecture/Database-Architecture.md`.

- **Code First only.** Schema = entity configurations + migrations. No database-first scaffolding, no manual schema edits.
- One `IEntityTypeConfiguration<T>` per entity in `Persistence/Configurations/`, applied with `ApplyConfigurationsFromAssembly`. No data annotations for persistence on Domain entities (Domain stays EF-free).
- Entity C# type is `TaskItem` mapped `ToTable("Tasks")`. Two FKs to Users are configured explicitly (`AssignedTo/AssignedTasks`, `CreatedBy/CreatedTasks`), all `OnDelete(DeleteBehavior.Restrict)`.
- Enums: `HasConversion<string>()`, `HasMaxLength(20)`, plus CHECK constraints derived from the enum names.
- Soft delete: global query filter on `TaskItem` only (`!IsDeleted`). Never call `IgnoreQueryFilters()` in application paths. Delete = set `IsDeleted` and `ModifiedDate` via the domain method.
- Reads: `AsNoTracking()` and project to read models/DTO-shaped records; never return entities from repositories used by the API. Writes: load tracked entity, call domain method, `SaveChangesAsync`.
- Filtering/sorting/paging use **LINQ** in `TaskRepository`. Priority sorts by an explicit severity `CASE` (Low<Medium<High<Critical), tie-break on `Id`.
- **Raw SQL is allowed only for the summary** (`SummaryReader`), via `Database.SqlQuery<T>` with **parameters** (`SqlParameter`/interpolated). Never concatenate values into SQL strings. Must contain `IsDeleted = 0`.
- Default project: resolved via `IsDefault = 1 AND IsDeleted = 0` in `DefaultProjectProvider`; never hard-code an id; never auto-create it at request time.
- Seeding lives in `Persistence/Seeding` (`ReferenceDataSeeder`, `DemoDataSeeder`), idempotent, run only through `--seed`. Credentials come from configuration/secrets; no real credentials.
- Migrations: `dotnet ef migrations add <IntentName>`; review the generated SQL (`migrations script`); **apply only after user approval**; never edit or delete an applied migration; never apply automatically at app start.
- DbContext is registered scoped; no static context; always pass `CancellationToken`.
