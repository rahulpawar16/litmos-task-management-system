# Task Management System — Project Memory

Approved requirements: `docs/requirements/`. Approved architecture: `docs/architecture/`, `docs/database/`. **Read the relevant doc before changing an area; do not copy its content into code comments or new docs.** Detailed, path-scoped coding standards live in `.claude/rules/`.

## 1. Project Goals (apply to every task)
1. Minimise irrelevant context and tokens: read only the files/docs a task needs; no whole-repo dumps; delegate wide searches.
2. Prevent architectural drift and unnecessary complexity: follow the approved ADRs; a deviation needs a new ADR approved by the user.
3. Human approval for consequential decisions/actions (see §14).
4. Repeatable, repository-specific workflows: use the skills in `.claude/skills/` and commands in §15.
5. Every completion claim is backed by a verification command that was actually run; report real output, failures and skipped checks honestly.
6. Must stay valid for a new repo and an existing enterprise codebase: discover repo conventions before imposing new ones.

## 2. Project Overview
Task Management System: authenticated users register/login, create and manage tasks, assign them to themselves or other active users, set status/priority, filter/sort, soft-delete, and see a dashboard summary. Every task belongs to one seeded **default project** whose `ProjectType` (Billable / NonBillable) classifies the task.

## 3. Business Requirements (essentials)
- Auth: registration, login, current user, Admin-only "add additional user" form (`/users/create`). New users: active, role `User`; clients can never choose a role. Inactive users cannot log in or receive tasks.
- Tasks: list, get by id, create, update, status update, soft delete, filter (status, priority, assignee, projectType), sort (createdDate, title, priority), paging, summary (`GET /api/tasks/summary`, parameterized raw SQL).
- Statuses: `Backlog, ToDo, InProgress, Done`. Priorities: `Low, Medium, High, Critical`. ProjectType: `Billable, NonBillable`. Validate on the backend.
- Permissions (approved): all signed-in users see all tasks; edit/status = creator, assignee or Admin; delete = creator or Admin; add user = Admin; creator always from JWT.
- Full rules: `docs/requirements/Business-Rules.md`, `User-Roles-and-Permissions.md`; acceptance: `Acceptance-Criteria.md`.

## 4. Approved Technology Stack
| Area | Technology |
|------|-----------|
| Frontend | Next.js (App Router), React, TypeScript (strict), CSS Modules / standard CSS, `fetch` via one service module |
| Backend | ASP.NET Core Web API, C#, .NET 10 LTS, Entity Framework Core |
| Database | Microsoft SQL Server (Windows authentication locally), EF Core Code First migrations |
| Auth | JWT bearer, `PasswordHasher<T>`, role-based authorization |
| Tests | xUnit, WebApplicationFactory, Jest + React Testing Library (2 components only), Playwright E2E |

## 5. Hard Rules (never violate)
- Frontend is **Next.js + React + TypeScript** only. **No Vite. No React Router.** No other UI frameworks/state libraries/UI kits.
- Backend is **ASP.NET Core Web API + C#**. ORM is **EF Core**; schema via **EF Core Code First migrations**; database is **SQL Server**.
- **No Dapper. No MongoDB.** Raw SQL only for the summary endpoint, parameterized, through EF's `Database.SqlQuery`.
- Auth is **JWT**. **Do not expose secrets** (no secrets in git, logs, frontend env, `NEXT_PUBLIC_*`, or chat).
- **Never bypass backend authorization.** UI hiding is cosmetic; the API enforces.
- **No unapproved dependencies.** Only the allow-list in `docs/architecture/System-Architecture.md` §11; anything else needs user approval first.
- **No Project Management functionality**: no project endpoints/pages/services/types, no project selector, no `/projects*`.
- **Every task uses the default project automatically**, resolved by the backend `DefaultProjectService` via `IsDefault`; project ids never appear in frontend or hard-coded in backend.
- **Additional users are onboarded through the simple `/users/create` form** (`POST /api/users`); no user-management module (no list/edit/delete/deactivate UI).
- Do not duplicate business rules in the frontend.

## 6. Repository Structure
```
src/frontend/                      Next.js app (own package.json)
src/backend/TaskManagement.Api|Application|Domain|Infrastructure/
tests/TaskManagement.UnitTests|IntegrationTests/   tests/e2e/ (Playwright)
docs/requirements|architecture|database|testing|reviews/
.claude/{settings.json,rules,agents,skills,hooks}
TaskManagement.sln  CLAUDE.md  README.md  .gitignore
```
Frontend: `app/ components/ features/{auth,users,tasks,dashboard}/ services/ hooks/ types/ utils/ styles/`.

## 7. Architecture Boundaries
- Dependency direction: `Api → Application → Domain`; `Infrastructure → Application, Domain`; Api references Infrastructure only to compose DI in `Program.cs`/`DependencyInjection`.
- Domain: entities, enums, invariants. No EF/ASP.NET/JSON. Application: services, DTOs, permissions, abstractions. Infrastructure: EF, repositories, raw-SQL summary, JWT/password, seeders. Api: thin controllers, middleware.
- Controllers contain no business logic; no EF types outside Infrastructure.
- Browser → Next.js `/bff/*` proxy → API. The JWT lives only in an HttpOnly cookie; browser code never sees it. All frontend API calls go through `src/frontend/services/apiClient.ts`.
- No CQRS, MediatR, AutoMapper, microservices, caching servers, queues.

## 8. Naming Conventions
- C#: `PascalCase` types/methods/properties, `_camelCase` private fields, `I` prefix interfaces, `Async` suffix on async methods, DTOs `XxxRequest`/`XxxResponse`, task entity class `TaskItem` (table `Tasks`). One public type per file; namespaces mirror folders.
- TypeScript: components `PascalCase.tsx`, hooks `useXxx.ts`, services `xxxService.ts`, types `PascalCase`, files otherwise `camelCase.ts`; CSS Modules `Component.module.css`. Route folders per Next.js (`[id]`).
- SQL/EF: tables plural PascalCase (`Users`, `Projects`, `Tasks`), constraints `PK_/FK_/UX_/IX_/CK_` prefixes (see `docs/database/`).
- JSON: `camelCase`; enum values PascalCase strings; routes lower-case plural nouns.

## 9. Coding Standards
- C#: nullable reference types on, warnings as errors, async/await end-to-end with `CancellationToken`, constructor DI, `record` DTOs, no `async void`, no static mutable state, `TimeProvider` for time.
- TypeScript: `strict`, no `any` (use `unknown` + narrowing), no default-exported utilities, functional components, server components by default, `'use client'` only where needed.
- Small, single-purpose functions; comments explain *why*, not *what*; no dead code or speculative abstractions.
- Prefer editing existing files; create files only when required by the structure above.

## 10. API Conventions
`/api/...`, JSON camelCase, string enums, ISO-8601 UTC dates, ProblemDetails errors with `code`/`errors`/`traceId`, offset paging envelope `{items,page,pageSize,totalCount,totalPages}`, 201 with `Location` on create, 204 on delete. Contract of record: `docs/architecture/API-Contracts.md` — **agree/update the contract (with the user) before parallel implementation**.

## 11. Database Conventions
Code-first only. Constraints, indexes and soft-delete filters defined in `IEntityTypeConfiguration<T>` classes. `int` identity keys, string enums + CHECK constraints, `datetime2(3)` UTC, FKs `Restrict`, filtered indexes `WHERE IsDeleted = 0`, one default project (filtered unique index). Migrations are reviewed (as SQL) and approved before being applied; applied migrations are never edited. Seeding via `--seed` command, never in migrations.

## 12. Authentication and Authorization
JWT (HS256, 60 min, no refresh) validated on every request plus an `IsActive` check. Policy `AdminOnly` for `POST /api/users`; resource-based task permissions in `TaskPermissions`. Password hashing via `PasswordHasher<T>` behind `IPasswordHasher`. Secrets via `dotnet user-secrets` / environment variables only. Cookie `HttpOnly; SameSite=Lax; Secure` (non-dev) + `X-CSRF` header + Origin check on writes. Details: `docs/architecture/Authentication-Architecture.md`.

## 13. Error Handling and Logging
- Backend: one global `IExceptionHandler` → ProblemDetails; throw `NotFound/Forbidden/Conflict/Validation` exceptions from services; never leak stack traces outside Development.
- Frontend: `apiClient` normalises errors into `ApiError`; 401 → clear session → `/login`; every view has loading/error/empty states.
- Logging: built-in `ILogger`, JSON console, message templates with named properties, `TraceId`/`UserId` scopes. **Never log passwords, tokens, hashes, or secrets.**

## 14. Human Approval Required (stop and ask)
Authorization/permission changes · new/changed ADRs or API contract · any new dependency · creating or applying migrations, dropping/removing anything in the DB · deleting files · `git commit`/`git push` (commit only when the user asks; never force-push) · deployments · editing secrets/env files or `.claude/` config · changing approved requirements. `.claude/settings.json` + hooks enforce part of this; do not rely on them alone.

## 15. Build and Run Commands (Windows / PowerShell; verify exist before first use)
```powershell
dotnet build TaskManagement.sln
dotnet test TaskManagement.sln --filter "FullyQualifiedName~<Name>"      # targeted first; full suite before reporting done
dotnet ef migrations script --project src/backend/TaskManagement.Infrastructure --startup-project src/backend/TaskManagement.Api
dotnet run --project src/backend/TaskManagement.Api -- --migrate         # applies migrations (approval required)
dotnet run --project src/backend/TaskManagement.Api -- --seed
dotnet run --project src/backend/TaskManagement.Api
cd src/frontend; npm run lint; npm run typecheck; npm test; npm run build; npm run dev
cd tests/e2e; npm run e2e
```
The solution and frontend scripts exist (scaffold phase done); `tests/e2e` (Playwright) does not exist yet. Next.js 16 names the route-gating file `proxy.ts` (formerly `middleware.ts`) — use `proxy.ts` in the authentication phase.

## 16. Testing Standards
xUnit unit tests with hand-written fakes (no mocking library); integration tests with `WebApplicationFactory` and a throw-away SQL Server database (never the dev DB); Jest for **exactly two** components (`StatusBadge`, `TaskForm`); Playwright for E2E. Run the smallest relevant test first, then the full suite before declaring a phase done. Record evidence (command + result) in `docs/requirements/Acceptance-Criteria.md`. Detail: `.claude/rules/testing.md`.

## 17. Git Conventions
Branch `main` is protected by convention: work on `feature/<short-name>` / `fix/<short-name>`. Small commits, imperative subject ≤72 chars, body explains why; end commits with the attribution line the environment provides. Commit only when asked; never push, force-push, amend published history, or commit secrets/`bin`/`obj`/`node_modules`. Detail: `.claude/rules/git-workflow.md`.

## 18. Coordinator Model (main agent)
The main agent is the **project coordinator**. It understands the requirement, picks the smallest set of agents, gives each a scoped brief, reviews results, and keeps the architecture consistent.

| Agent | Owns (may edit) | Must not edit |
|-------|-----------------|---------------|
| `software-architect` | `docs/architecture/**`, `docs/reviews/**` (ADR changes need approval) | source code |
| `backend-developer` | `src/backend/{Api,Application,Domain}/**`, `Infrastructure/Security/**` | `Infrastructure/Persistence/**`, frontend, tests |
| `database-specialist` | `src/backend/TaskManagement.Infrastructure/Persistence/**`, `docs/database/**` | controllers, services, frontend |
| `frontend-developer` | `src/frontend/**` (incl. Jest tests for the 2 components) | backend, `tests/**` |
| `qa-engineer` | `tests/**`, `docs/testing/**`, evidence log in `Acceptance-Criteria.md` | production code (reports defects instead) |

Coordination rules:
1. **One writer per file at a time.** Never run two agents that can touch the same path in parallel; sequence them or split by the ownership table.
2. **Contract first:** before parallel backend/frontend work, the API contract (`API-Contracts.md`) must be agreed and unchanged; contract changes go through the architect and the user.
3. Parallelism is allowed only across disjoint owned areas (e.g., frontend + database), never for the same files.
4. Subagents cannot spawn subagents; the coordinator hands results between them, summarising rather than pasting large outputs.
5. The coordinator reviews every agent result against the docs, resolves conflicts (architecture wins; unresolved → ask the user), and runs/reads verification before reporting completion.
6. Agent briefs state: goal, files to read, files owned, acceptance criteria ids, verification to run, and "do not edit anything else".
