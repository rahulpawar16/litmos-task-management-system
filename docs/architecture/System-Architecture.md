# System Architecture

Status: **APPROVED (D1–D9)** · Based on the approved PRD (`docs/requirements/`). No code exists yet.

## 1. Overview

Two independently deployable applications and one database:

| Component | Technology | Responsibility |
|-----------|-----------|----------------|
| **Frontend** (`src/frontend`) | Next.js (App Router), React, TypeScript, CSS Modules | Rendering, navigation, forms, usability-only validation, API communication, auth-aware UI. Thin server-side proxy ("BFF") that holds the session cookie. |
| **Backend** (`src/backend`) | ASP.NET Core Web API, C#, **.NET 10 LTS**, EF Core | Authentication, authorization, business rules, validation, data access, security enforcement, API responses. |
| **Database** | SQL Server (Windows auth locally), EF Core code-first | Persistence, referential integrity, constraints. |

The frontend **never** contains business rules (permissions, assignee rules, project resolution, classification). It reflects what the API allows and displays API validation errors.

## 2. Runtime View

```
 Browser ──(same-origin /bff/*, HttpOnly cookie)──▶ Next.js server ──(Authorization: Bearer JWT)──▶ ASP.NET Core API ──▶ SQL Server
```

- The browser only ever talks to the Next.js origin. Next.js route handlers (`/bff/*`) read the JWT from the HttpOnly cookie and forward requests to the API with a `Authorization: Bearer` header.
- The API is stateless (JWT), so it can scale horizontally. It is not called directly by browsers → no CORS surface and no token in browser JavaScript (see Authentication-Architecture.md).
- No message queue, cache server, API gateway, microservices, CQRS or event sourcing. Not needed at this scale (ADR-003).

## 3. Repository Structure

Repository root = `litmos-task-management-system` (the brief's `TaskManagementSystem/`).

```
/
├─ src/
│  ├─ frontend/                       Next.js app (own package.json)
│  └─ backend/
│     ├─ TaskManagement.Api/
│     ├─ TaskManagement.Application/
│     ├─ TaskManagement.Domain/
│     └─ TaskManagement.Infrastructure/
├─ tests/
│  ├─ TaskManagement.UnitTests/
│  ├─ TaskManagement.IntegrationTests/
│  └─ e2e/                            Playwright (own package.json; see §6)
├─ docs/
│  ├─ requirements/  architecture/  database/  testing/  reviews/
├─ .claude/
│  ├─ agents/  rules/  skills/
├─ CLAUDE.md   README.md   .gitignore
└─ TaskManagement.sln                 (solution at root, references backend + test projects)
```

Notes: `tests/e2e` is an addition to the listed layout (frontend E2E does not belong in either .NET test project); it holds only Playwright specs. `.claude/*` and `CLAUDE.md` are created during environment setup, not now.

## 4. Backend Layers (summary — detail in Backend-Architecture.md)

| Layer | Owns | Depends on |
|-------|------|-----------|
| **Domain** | Entities (User, Project, Task), enums, invariants/behaviour, domain exceptions | nothing |
| **Application** | Use-case services, DTOs, permission rules, abstractions (repositories, `IPasswordHasher`, `ITokenService`, `ICurrentUser`), app exceptions | Domain |
| **Infrastructure** | EF Core `DbContext`, configurations, migrations, repositories, raw-SQL summary reader, JWT/password implementations, seeders | Application, Domain |
| **Api** | Controllers, middleware, auth wiring, DI composition root, Swagger, Program.cs | Application, Infrastructure (composition only) |

Dependencies point inward. Controllers contain no business logic.

## 5. Frontend Overview (detail in Frontend-Architecture.md)

Feature folders `auth`, `users`, `tasks`, `dashboard`; one API client in `services/`; middleware gates routes; no project-related code.

## 6. Testing Architecture

| Level | Tooling | Scope |
|-------|---------|-------|
| Backend unit | xUnit, hand-written fakes (no mocking library) | Domain behaviour, services, permission rules, validators |
| Backend integration | xUnit + `WebApplicationFactory<Program>` + real SQL Server test database (unique DB name per run, dropped after; Windows auth) | HTTP → DB: auth, CRUD, filters/sort/paging, soft delete, summary SQL, 401/403/404 |
| Frontend component | Jest + React Testing Library | **Exactly 2 components** (`StatusBadge`, `TaskForm`) per the brief |
| End-to-end | Playwright against a running frontend + API + test DB | Login, create task, filter, status change, delete, dashboard, admin add-user, redirects |

Interpretation to confirm: your "frontend component and integration testing" is met by the 2 Jest component tests (limit stated in the original brief) plus backend integration tests and Playwright E2E. If you want Jest *integration* tests as well, say so — it expands the Jest scope beyond two files.

Tests never use the development database. Evidence of each run is recorded in `Acceptance-Criteria.md` (G5).

## 7. Project Governance in the Repo (G1–G6)

Created at environment setup:
- `CLAUDE.md` (short): build/test/migrate/run commands, layer rules, "no new dependency without approval", "never claim done without running verification", links to docs instead of copying them.
- `.claude/rules/` — path-scoped rules (backend layering, frontend service-layer rule, migrations need approval).
- `.claude/skills/` — repeatable workflows (add-endpoint, add-migration, verify-phase).
- `.claude/agents/` — optional reviewer agents (e.g., architecture-drift review).
- `docs/reviews/` — review outputs; `docs/testing/` — test plans and evidence.

## 8. Configuration and Environments

| Setting | Where | Notes |
|---------|-------|-------|
| `ConnectionStrings:Default` | backend config | `Server=localhost;Database=TaskManagement;Integrated Security=true;TrustServerCertificate=true` (local only; server name to confirm in setup) |
| `Jwt:Issuer/Audience/AccessTokenMinutes` | `appsettings.json` | non-secret |
| `Jwt:SigningKey` | **user-secrets** (dev) / environment variable or secret store (other) | never in git, never in frontend |
| `DefaultProject:Name/Description/ProjectType` | `appsettings.json` | used only when the seeder creates the project |
| `Bootstrap:AdminEmail/AdminFullName/AdminPassword`, `Seed:DemoUserPassword` | user-secrets / env | seed credentials, never committed |
| `BACKEND_BASE_URL`, `SESSION_COOKIE_NAME` | frontend server env (**not** `NEXT_PUBLIC_*`) | |

Proposed local ports (adjustable): API `https://localhost:7080`, frontend `http://localhost:3000`.

## 9. Assumptions

1. Local SQL Server instance is reachable as the default/`localhost` instance with Windows auth; to be verified during setup (the environment check was not run yet).
2. .NET 10 SDK and a current Node LTS are installed or installable; not yet verified.
3. All approved PRD defaults (A1–A8, Q1–Q14) stand.
4. Single deployment region, single SQL Server; no read replicas.
5. IDs are `int` identity; `DateTime` values stored UTC.
6. Users are not deactivated through the application; `IsActive` changes at DB level only.

## 10. Technical Risks

| # | Risk | Impact | Mitigation |
|---|------|--------|-----------|
| R1 | Windows authentication works only for processes running as a Windows identity with DB access | CI / containers / hosted environments fail to connect | Connection string via config; document SQL-auth override for CI; tests need a SQL Server reachable by the runner |
| R2 | Stateless JWT cannot be revoked at logout | Stolen token valid until expiry | 60-min lifetime, HttpOnly cookie, per-request `IsActive` check; accepted for scope (no refresh/denylist) |
| R3 | BFF proxy adds a hop and a second place for auth logic | Latency, drift | Proxy is generic and logic-free (cookie ↔ bearer); contract tests in E2E |
| R4 | Priority stored as string sorts alphabetically | Wrong order | Sort via explicit CASE mapping in LINQ; integration test AC-24 |
| R5 | Seeding the default project/Admin in production | Missing project → task creation fails; weak bootstrap password | Idempotent explicit `seed` command; health check verifies exactly one default project; bootstrap password from secret, creation only if no admin exists |
| R6 | Extra NuGet dependencies for password hashing and Swagger UI | Supply-chain / "no unnecessary packages" | Each listed in Architecture-Decisions.md for approval; nothing else added |
| R7 | .NET 10 / EF Core 10 / Next.js package versions not yet verified against this machine | Setup surprises | Verify during environment setup before pinning |
| R8 | Per-request `IsActive` lookup | One extra indexed PK query per request | Acceptable now; short in-memory cache possible later without API change |
| R9 | Playwright downloads browser binaries | Large download, needs approval | Ask before install |
| R10 | Raw SQL summary bypasses EF query filter | Soft-deleted rows could leak into counts | Explicit `IsDeleted = 0` predicate; integration test AC-34 |

## 11. Dependency Allow-list (for approval)

**Backend (NuGet):** `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.Extensions.Identity.Core` (password hasher only), `Microsoft.AspNetCore.OpenApi`, `Swashbuckle.AspNetCore.SwaggerUI` (UI only; see ADR-015).
**Backend tests:** `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `Microsoft.AspNetCore.Mvc.Testing`.
**Frontend:** `next`, `react`, `react-dom`, `typescript`, `@types/*`, `eslint`, `eslint-config-next`.
**Frontend tests:** `jest`, `jest-environment-jsdom`, `@testing-library/react`, `@testing-library/jest-dom`, `@testing-library/user-event`, `@playwright/test`.
**Not used:** Axios, Dapper, MongoDB, FluentValidation, MediatR/CQRS libs, AutoMapper, Serilog, mocking libraries, UI kits, state-management libraries.
