# Architecture Decision Records

All ADRs are **Approved** (decisions D1–D9 accepted 2026-12-12). After approval they are binding (G2): changing one needs a new ADR that supersedes it.

| ADR | Title |
|-----|-------|
| 001 | Next.js App Router for the frontend |
| 002 | Separate frontend and backend applications |
| 003 | Layered (Clean-style) backend, no CQRS/microservices |
| 004 | EF Core Code First with reviewed migrations |
| 005 | SQL Server with Windows authentication |
| 006 | JWT bearer authentication, HS256 |
| 007 | Enums stored as strings |
| 008 | Default project via IsDefault + seeding |
| 009 | ProjectType classification on Project |
| 010 | Soft deletion |
| 011 | Raw SQL for the summary endpoint |
| 012 | API error handling (ProblemDetails) |
| 013 | Token transport: HttpOnly cookie + BFF proxy |
| 014 | Password hashing with ASP.NET Core `PasswordHasher<T>` |
| 015 | OpenAPI/Swagger tooling |

---

## ADR-001 — Next.js App Router
**Context:** Required stack; need route-level auth gating and a place for a thin server-side proxy.
**Decision:** Next.js App Router, TypeScript strict, CSS Modules. Pages are server components wrapping client feature components; route groups `(auth)` and `(app)` separate layouts; `middleware.ts` gates routes; route handlers host the BFF.
**Consequences:** + built-in routing/layouts/middleware/route handlers, no extra libs. − Client-side data fetching means no SSR'd data (accepted, see Frontend-Architecture §4); Next.js release cadence needs version pinning.
**Alternatives:** Pages Router (legacy), SPA with Vite (no middleware/server proxy).

## ADR-002 — Separate frontend and backend
**Context:** Brief mandates independent apps; backend must own all rules.
**Decision:** Two apps in one repo, communicating only over HTTP/JSON. Frontend holds no business rules; the API returns computed `permissions` and validation errors.
**Consequences:** + independent deploy/scale/test; clear security boundary. − Two build pipelines; DTO types mirrored in `types/api.ts` (kept in sync by contract tests/E2E, no code-gen tool now).
**Alternatives:** Next.js full-stack with server actions + direct DB (violates brief); .NET-hosted SPA.

## ADR-003 — Layered backend: Api / Application / Domain / Infrastructure
**Context:** Need maintainability and testability without over-engineering for 3 tables.
**Decision:** Four projects with inward dependencies. Application services are plain classes calling narrow repository interfaces. No MediatR, CQRS, event sourcing, AutoMapper, or microservices. Feature folders inside Application keep it modular.
**Consequences:** + testable with fakes; EF isolated; easy to explain/enforce. − Some boilerplate (interfaces, DTO mapping) accepted. Architecture drift guarded by `.claude/rules` and review.
**Alternatives:** Single project (faster now, erodes boundaries); full CQRS (no clear need).

## ADR-004 — EF Core Code First, reviewed migrations
**Decision:** Schema defined by entity configurations; every migration reviewed (as generated SQL) and approved before applying; applied by explicit `--migrate` command, never at startup; applied migrations never edited.
**Consequences:** + reproducible schema, history in git. − Requires discipline on review; auto-migrate convenience forgone for safety.
**Alternatives:** DB-first, hand-written SQL scripts.

## ADR-005 — SQL Server, Windows authentication locally
**Decision:** SQL Server; connection string `Integrated Security=true`. Everything environment-specific via configuration.
**Consequences:** + no DB password to protect locally. − Does not work for CI/containers/other hosts without an override (R1) — documented, SQL auth variant supplied via secret env var when needed. Tests need a reachable SQL Server.
**Alternatives:** LocalDB, SQLite for tests (different SQL dialect → would not validate raw SQL/filtered indexes).

## ADR-006 — JWT bearer authentication
**Decision:** API issues HS256 JWTs (60 min, no refresh), validates issuer/audience/lifetime/signature; additional per-request `IsActive` check; role claim for authorization policies; resource-based checks in Application.
**Consequences:** + stateless, scalable, simple. − No server-side revocation (R2); HS256 key must stay secret (stored in user-secrets/env). Upgrade path: RS256 + refresh tokens via new ADR.
**Alternatives:** Cookie sessions on API (stateful), ASP.NET Identity full framework (too heavy; user table is specified by us), OAuth/OIDC provider (out of scope).

## ADR-007 — Enums stored as strings
**Context:** Status, Priority, ProjectType, Role.
**Decision:** `nvarchar(20)` columns with EF `HasConversion<string>()` and CHECK constraints; API exposes the same names; invalid values rejected at binding (integers refused) and in DB.
**Consequences:** + readable data/queries, order-independent, safe renames guarded by migrations. − Larger than ints; **Priority cannot sort natively** → explicit CASE ordering (R4); adding a value needs a migration to update the CHECK.
**Alternatives:** int storage (compact, but opaque and fragile to reordering); lookup tables (extra joins/tables not justified).

## ADR-008 — Default project via `IsDefault` flag and explicit seeding
**Decision:** The default project is the row with `IsDefault = 1`, resolved by `DefaultProjectService` (cached id). Created by an idempotent `--seed` command (not by migration); guarded by filtered unique index, CHECK constraint, domain guard, health check. No ID in any code or config.
**Consequences:** + environment-specific name/type from configuration; no hard-coded IDs; extension to multi-project needs only a new selection path. − Deployment must run `--seed` (health check flags omission).
**Alternatives:** `HasData` in migration (fixed values and IDs, mixes config with schema); app auto-creates at startup (hidden side effects in prod).

## ADR-009 — ProjectType classification on Project
**Decision:** Billable/NonBillable lives on `Projects.ProjectType`; tasks inherit by join (approved A8). No per-task classification column.
**Consequences:** + single source of truth, ready for multi-project. − With one project all tasks share one class (PRD C2); filter/summary correct but one bucket is always zero until more projects exist.
**Alternatives:** Task-level flag (contradicts the brief's project-based classification, allows inconsistency).

## ADR-010 — Soft deletion
**Decision:** `IsDeleted` on Tasks (and Projects for extensibility); EF global filter on Tasks; filtered indexes; delete = update; no restore/purge in app; second delete returns 404.
**Consequences:** + recoverable by DB admin, auditable; FK integrity preserved. − Every raw SQL must repeat the predicate (R10); data grows unbounded (acceptable now).
**Alternatives:** Hard delete; archive table.

## ADR-011 — Raw SQL for the summary
**Decision:** `GET /api/tasks/summary` uses a single parameterized SQL statement through `Database.SqlQuery<T>` in `SummaryReader` (Infrastructure), behind `ISummaryReader`. No Dapper.
**Consequences:** + one round trip, explicit control, satisfies the brief. − Bypasses query filter and model mapping; mitigated by explicit predicate, integration tests (AC-33–36), and no string concatenation.
**Alternatives:** LINQ GroupBy (forbidden by brief), stored procedure (would add schema objects outside migrations' normal flow).

## ADR-012 — API error handling
**Decision:** One global `IExceptionHandler` maps domain/application exceptions to RFC 7807 ProblemDetails with `code`, `errors`, `traceId`; model-validation failures use the same shape; stack traces only in Development; consistent codes drive frontend behaviour.
**Consequences:** + uniform contract, simple client handling. − Exceptions used for control flow on expected failures (acceptable for this scale; no Result<T> library).
**Alternatives:** Result pattern throughout; per-controller try/catch.

## ADR-013 — Token transport: HttpOnly cookie + BFF proxy
**Context:** Requirement prefers HttpOnly cookies with CSRF protection; Next.js middleware needs the session readable server-side; JWT secret must never reach the browser.
**Decision:** After login the Next.js route handler stores the API's JWT in an HttpOnly, SameSite=Lax, Secure (non-dev) cookie; browser calls same-origin `/bff/*`; a generic proxy attaches `Authorization: Bearer` and forwards to the API. CSRF defended via SameSite + required `X-CSRF` header + Origin check. No refresh tokens; logout clears cookie.
**Consequences:** + token not reachable from JS; API stays a clean bearer API; no CORS. − An extra hop and a small proxy to maintain; revocation limits (R2/R3).
**Alternatives:** Bearer in localStorage (XSS exposure); API-set cookie across origins (CORS/SameSite complexity); Next.js server-component-only fetching (no client interactivity path).

## ADR-014 — Password hashing
**Decision:** `Microsoft.Extensions.Identity.Core` `PasswordHasher<User>` behind `IPasswordHasher` (PBKDF2, random salt, versioned format, rehash support). Policy ≥8 with upper/lower/digit.
**Consequences:** + vetted implementation, no hand-rolled crypto. − Adds one NuGet package (needs approval) and PBKDF2 rather than Argon2 (swap possible behind the interface).
**Alternatives:** `Rfc2898DeriveBytes` custom wrapper (rolling own format), BCrypt/Argon2 packages (new third-party dependencies).

## ADR-015 — OpenAPI/Swagger tooling
**Context:** .NET 10 ships `Microsoft.AspNetCore.OpenApi` (document generation) but not a Swagger UI.
**Decision (proposed):** `Microsoft.AspNetCore.OpenApi` for the document + `Swashbuckle.AspNetCore.SwaggerUI` for the browsable UI, Development only, with Bearer security scheme. Exact packages/versions confirmed at environment setup before pinning (R7).
**Consequences:** + Swagger UI as the brief requires with minimal packages. − Two packages; if compatibility problems appear, fall back to the OpenAPI document only and ask for approval of an alternative.
**Alternatives:** Full Swashbuckle (larger), Scalar/NSwag (not requested).

---

## Decisions Needing Your Explicit Approval

| # | Decision | Recommendation |
|---|----------|----------------|
| D1 | ADR-013 BFF/cookie token transport | Approve |
| D2 | ADR-014 add `Microsoft.Extensions.Identity.Core` | Approve |
| D3 | ADR-015 Swagger packages | Approve (verify at setup) |
| D4 | Default project + Admin created by `--seed` command, not migration (ADR-008) | Approve |
| D5 | Add `assignedToMe` query param and `permissions` object on task responses (API-Contracts §8) | Approve |
| D6 | `tests/e2e` folder added to the prescribed structure | Approve |
| D7 | Frontend "integration testing" = backend integration + Playwright E2E; Jest stays at 2 component tests | Approve or widen |
| D8 | No CORS (API not browser-facing); replaces FR-SYS-06 "CORS restricted to Next.js origin" | Approve |
| D9 | EF global query filter on Tasks only (not Projects); replaces NFR-DATA-04 wording | Approve |
