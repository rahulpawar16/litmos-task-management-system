# Database Architecture

Detail lives in `docs/database/` (Database-Schema.md, Entity-Relationships.md, Indexing-Strategy.md). This file records the architectural approach.

## 1. Approach
- SQL Server, **EF Core code-first**; schema changes only via reviewed migrations (`src/backend/TaskManagement.Infrastructure/Persistence/Migrations`). Migrations are **applied only after human approval** and only through `dotnet run … -- --migrate`, never automatically at app start.
- Local connection uses Windows authentication; no DB password exists anywhere.
- Three tables: `Users`, `Projects`, `Tasks`. No other tables (no refresh-token, audit, or join tables).
- Integrity is enforced **in the database** (FKs, unique/filtered indexes, CHECK constraints), not only in code.

## 2. Key Design Choices
| Topic | Choice | Why |
|-------|--------|-----|
| Keys | `int IDENTITY` PKs | simple, compact clustered keys (Q7) |
| Enums | stored as `nvarchar` names + CHECK constraints, EF `HasConversion<string>()` | readable data, safe against enum reordering, DB-validated (ADR-007) |
| Dates | `datetime2(3)`, UTC, default `SYSUTCDATETIME()` | no timezone ambiguity |
| Soft delete | `IsDeleted bit` on Tasks (and Projects) + EF global query filter on **Tasks**; filtered indexes `WHERE IsDeleted = 0` | active queries touch only live rows (ADR-010) |
| Deletes | all FKs `ON DELETE NO ACTION` (Restrict) | prevents accidental data loss; users/projects cannot vanish under tasks |
| Email | stored trimmed + lower-cased; unique index | case-insensitive uniqueness independent of collation |
| Concurrency | none (last write wins; Q14) | out of scope; `rowversion` can be added by migration later |

## 3. Default Project Strategy ("exactly one default project")
Guarantees are layered:

1. **Creation:** `ReferenceDataSeeder` (`--seed`) creates the project if no row with `IsDefault = 1` exists. Name/description/`ProjectType` come from `DefaultProject:*` configuration. Idempotent: an existing default project is **never overwritten** (type changes are an explicit, reviewed data change, not a config flip).
2. **At most one:** filtered unique index `UX_Projects_IsDefault ON Projects(IsDefault) WHERE IsDefault = 1` — the database rejects a second default regardless of code paths. (Non-default projects remain unconstrained, which keeps the table extensible.)
3. **Never deleted/disabled:** `CK_Projects_Default_NotDeleted CHECK (NOT (IsDefault = 1 AND IsDeleted = 1))`; domain method `Project.MarkDeleted()` throws for the default; no endpoint exists.
4. **At least one at runtime:** `DefaultProjectProvider` queries `IsDefault = 1 AND IsDeleted = 0`; if absent it throws a configuration error (logged critical, task creation → 500). The `/health` endpoint exposes the same check so deployments detect it before users do.
5. **No hardcoded ID:** the id is resolved by the backend service and cached in memory (5 min); frontend never receives or sends a project id.

Deployment sequence (first install): `--migrate` → `--seed` → start app → verify `/health`.

Why not seed in a migration (`HasData`)? Project name/type are deployment configuration and the Admin bootstrap needs secrets; a migration would freeze environment-specific values into schema history. Trade-off noted in ADR-008.

## 4. Billable / NonBillable
`Projects.ProjectType` is the only classification source (A8). A task's classification = join to its project. Filtering by `projectType` and summary split are joins on `Tasks.ProjectId`. Extensible: more projects later = more rows, no schema change.

## 5. Raw SQL Summary
Single parameterized statement via `Database.SqlQuery<SummaryRow>` with conditional aggregation and `INNER JOIN Projects` (SQL in Database-Schema.md §6). Explicit `IsDeleted = 0` because raw SQL bypasses EF's query filter. All values (user id, enum names) are parameters — no string concatenation.

## 6. Seeding Data Sets
| Seeder | Runs when | Creates |
|--------|-----------|---------|
| ReferenceDataSeeder | `--seed` (any env) | default project; bootstrap Admin if none exists (from secrets) |
| DemoDataSeeder | `--seed` and `Development` only | ≥1 extra active user (plus optionally one inactive user), ≥10 tasks across all statuses/priorities/≥2 assignees, ≥1 soft-deleted task. Passwords from `Seed:DemoUserPassword` secret. |

Both use "insert if missing" keyed on email / default flag / task title marker; safe to re-run. Because there is a single project, every seeded task shares its `ProjectType` (PRD C2).

## 7. Test Databases
Integration tests create `TaskManagement_Test_<guid>`, apply migrations + reference seed, drop after the run; they never target the dev database.

## 8. Risks
| Risk | Mitigation |
|------|-----------|
| Filtered indexes require specific `SET` options (QUOTED_IDENTIFIER etc.) | EF/ADO defaults satisfy them; integration tests cover inserts/updates |
| Query filter on Tasks + required navigations produce EF warnings | Filter only Task; Project/User read via explicit queries; verified in tests |
| String enums can drift from DB CHECK list | Single source: constraint SQL generated from enum names in the EF configuration |
| Offset paging with `COUNT` on large tables | Indexed filtered scans; acceptable for scope, keyset later |
