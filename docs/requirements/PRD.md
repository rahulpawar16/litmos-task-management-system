# Product Requirements Document — Task Management System

| | |
|---|---|
| Status | **APPROVED** — all recommended defaults in §9 accepted. Architecture design: `docs/architecture/` |
| Date | 2026-12-12 |
| Repository state | Greenfield (only `README.md` + initial commit) |
| Companion docs | Functional-Requirements, Non-Functional-Requirements, Business-Rules, User-Roles-and-Permissions, User-Flows, Acceptance-Criteria (same folder) |

---

## 1. Purpose

Build a small, scalable task management system where authenticated users create, assign, track, filter and summarise tasks. Every task belongs to a single **default project**, seeded in the database, whose `ProjectType` (Billable / NonBillable) classifies the work. The data model leaves room for future multi-project support, but **no project-management functionality is built now**.

## 2. Project Governance Goals (apply to every phase)

These are standing working rules for the whole project. Each is paired with how it is enforced.

| # | Goal | How it is enforced |
|---|------|--------------------|
| G1 | Minimise irrelevant context and token use | Small focused docs (this set); a short repo-root `CLAUDE.md` pointing to them rather than repeating them; read only the files a task needs; no large file dumps. |
| G2 | Prevent architectural drift and unnecessary complexity | Architecture decisions recorded once (ADR-style, Phase 2) and treated as binding; any deviation requires an approved ADR amendment. No new package/framework without approval. |
| G3 | Human approval over consequential decisions | Decision register (§9) and phase gates (§10). Approval required for: authorization rules, schema changes/migrations, new dependencies, destructive or outward-facing actions (push, publish, DB changes). |
| G4 | Repeatable, repository-specific AI workflows | Commands to build/test/migrate/run captured in `CLAUDE.md` and repo scripts; conventions (naming, layering, folder layout) documented once. |
| G5 | Every completion claim backed by verification actually run | "Done" = the relevant build, tests, or manual check was executed and its real output reported. Failures and skipped checks are stated, not hidden. Maps to [Acceptance-Criteria.md](Acceptance-Criteria.md). |
| G6 | Works for a new repo *and* an existing enterprise codebase | Requirements/docs are technology-neutral where possible; conventions are discovered from the repo before being imposed; no assumptions about repo layout beyond what is documented. |

## 3. Scope

### 3.1 In scope
- User registration, login, current-user retrieval, and an "add additional user" form.
- Task CRUD (soft delete), status update, priority, assignment, retrieval by ID.
- Filtering (status, priority, assignee, project type) and sorting (created date, title, priority).
- Dashboard + `GET /api/tasks/summary` (parameterized raw SQL).
- One seeded default project; every task attaches to it automatically.
- Seed data (≥2 users, exactly 1 default project, ≥10 tasks).
- Unit, integration and end-to-end tests (see NFR).

### 3.2 Explicitly out of scope
- Any Project Management module: no project create/edit/list/delete API or UI, no `/projects*` routes, no project selector in forms.
- Full user administration: no user list/edit/delete/deactivate screens, no complex workflows.
- Password reset, email verification, refresh tokens, MFA, SSO (unless approved later).
- Comments, attachments, notifications, audit UI, time tracking/invoicing.
- Dapper, MongoDB, or any technology not listed in §4.

## 4. Technology (as specified; nothing added)

| Layer | Choice |
|-------|--------|
| Frontend | React, Next.js (App Router, middleware for session gating), TypeScript, standard CSS / CSS Modules, `fetch` through **one** API service module (Axios only if a concrete need arises and is approved) |
| Backend | ASP.NET Core Web API, C#, EF Core (code-first + migrations), layered architecture |
| Database | MS SQL Server, Windows (integrated) authentication on this machine |
| Auth | JWT Bearer, secure password hashing, role-based authorization |
| Testing | xUnit (backend), Jest (frontend, **2 component tests only**), integration + E2E tests |
| VCS | Git |

## 5. Users and Roles (summary — detail in User-Roles-and-Permissions.md)

- **User** (default role): signs in, manages tasks, sees dashboard.
- **Admin**: everything a User can do, plus privileged actions (proposed: adding users). Never selectable by clients.

## 6. Domain Model (summary)

- **User** — Id, FullName, Email (unique), PasswordHash, Role, IsActive, CreatedDate
- **Project** — Id, Name, Description, ProjectType, CreatedDate, ModifiedDate, IsDefault, IsDeleted
- **Task** — Id, ProjectId (FK), Title, Description, Status, Priority, AssignedToUserId (FK), CreatedByUserId (FK), CreatedDate, ModifiedDate, IsDeleted
- Relationships: Project 1—* Task; User 1—* Task (assigned); User 1—* Task (created). All FKs enforced; delete behaviour `Restrict` (no cascade).
- Scalability hooks (no extra features): `Task.ProjectId` is a real FK from day one; a backend `IDefaultProjectProvider`-style service resolves the default project so a future "project picker" only changes that one seam; a filtered unique index guarantees at most one `IsDefault = true` project.

## 7. Key Product Behaviours (summary)

1. Creating a task never asks for a project; the backend resolves the default project and sets `ProjectId`.
2. The creator is always taken from the JWT, never from the request body.
3. A task can be assigned to oneself or any **active** user; inactive users cannot log in nor receive assignments.
4. Billable / NonBillable classification of a task = its project's `ProjectType`.
5. Deleting a task sets `IsDeleted`; deleted tasks disappear from lists, lookups, filters, and the summary.
6. The default project cannot be deleted (no endpoint exists; service/DB guards as defence in depth).

## 8. Gaps, Conflicts and Assumptions Found

| ID | Finding | Type | Proposed resolution |
|----|---------|------|---------------------|
| C1 | **Status enum mismatch.** §4 lists `Backlog, To Do, In Progress, Done`; §7 lists only `ToDo, InProgress, Done`; dashboard has no Backlog tile. | Conflict | Include **Backlog** (4 values: `Backlog, ToDo, InProgress, Done`); dashboard shows all four. → Q1 |
| C2 | **Billable vs. one default project.** Classification lives on the project and every task is in one project, so every task has the *same* classification; billable/non-billable dashboard split and filter are degenerate, and seeding "both classifications" is impossible without a second project. | Conflict | Keep classification on the Project (as specified). Dashboard shows both buckets (one will be 0). Seed one project only. Filter by project type still implemented. → Q2 |
| C3 | **Registration vs. onboarding.** Public `/register` *and* "add user after login" overlap; "default User role" for both means nobody can ever become Admin. | Gap | Need an Admin bootstrap path. → Q3, Q4 |
| C4 | **Seed users need passwords** but "never seed real credentials". | Gap | Seed passwords come from local config/user-secrets (not committed); documented dev-only values; hashed at seed time. → Q5 |
| C5 | **Assignee dropdown needs a user list**, but no user-listing endpoint/screen is allowed. | Gap | Add a minimal read-only `GET /api/users/lookup` (Id, FullName; active only) — a picker feed, not user management. → Q6 |
| C6 | `GET /api/tasks/summary` vs `GET /api/tasks/{id}` route ambiguity. | Technical | Constrain `{id}` by type; literal `summary` route wins. |
| C7 | ID type not specified. | Gap | Proposed: `int` identity for Project/Task/User (simple, sortable) or `Guid`. → Q7 |
| C8 | No pagination specified; unbounded list is a scale risk ("scalable"). | Gap | Server-side paging (default 20, max 100) on `GET /api/tasks`. → Q8 |
| C9 | Windows authentication works for local SQL Server only; CI/other machines/containers need another connection string. | Constraint | Connection string via configuration; integrated security locally; documented override for CI. |
| C10 | Next.js middleware cannot read `localStorage`; session must be a cookie. | Technical | Store JWT in an `HttpOnly`, `SameSite=Lax`, `Secure` (in prod) cookie set by a Next.js route handler; the service module forwards it as `Authorization: Bearer`. |
| C11 | "Integration and end-to-end testing" has no tool named. | Gap | Backend integration: xUnit + `WebApplicationFactory` (+ SQL Server test DB). E2E: Playwright (one new dev dependency). → Q9 |
| C12 | Runtime versions unspecified. | Gap | Latest LTS of .NET and current stable Next.js, whatever is installed locally. → Q10 |
| C13 | Update permissions, visibility scope, concurrency, field limits unspecified. | Gap | Defaults in Business-Rules.md; authorization ones need approval (§9). |

## 9. Decision Register — Approval Needed

Recommended defaults are marked ★. **Authorization decisions (A) must be approved before implementation.**

| ID | Decision | Options | Recommendation |
|----|----------|---------|----------------|
| **A1** | Who can sign in? | any active user | ★ Any user with `IsActive = true` and valid credentials |
| **A2** | Who can use `/register` (public)? | (a) open to anyone → role `User`; (b) only works while zero users exist (bootstrap first Admin); (c) removed | ★ (a) as specified, role always `User` — *plus* Admin from seed (Q3) |
| **A3** | Who can add additional users (`/users/create`)? | (a) any authenticated user; (b) Admin only | ★ (b) Admin only. Prevents unlimited account creation; requirement says "role-based when required". |
| **A4** | Can users assign tasks to self and others? | yes / self only | ★ Yes: self or any other active user |
| **A5** | Who can view tasks? | all tasks / only own | ★ All authenticated users see all active tasks (it is a shared team board; "Tasks assigned to me" is a dashboard metric and filter) |
| **A6** | Who can update a task? | anyone / creator+assignee+Admin | ★ Creator, assignee, or Admin may edit & change status |
| **A7** | Who can soft-delete a task? | anyone / creator / creator+Admin | ★ Creator or Admin |
| **A8** | Billable classification source | project-level / task-level | ★ Project-level (`Project.ProjectType`), read-only for users |
| Q1 | Include `Backlog` status? | yes/no | ★ Yes (4 values) |
| Q2 | Seed a 2nd (non-default, non-deletable-by-API) project to demo NonBillable? | yes/no | ★ No — exactly one project, as stated; default type = `Billable` (configurable) |
| Q3 | How is the first Admin created? | seed / first registrant | ★ Seeded Admin user (+ seeded normal user), passwords from local config |
| Q4 | Can any signed-in user choose role on add-user? | — | ★ No; always `User` (Admin can never be client-chosen) |
| Q5 | Password policy | — | ★ Min 8 chars, upper+lower+digit; hashing via ASP.NET Core `PasswordHasher<T>` (PBKDF2) — no extra package |
| Q6 | Allow `GET /api/users/lookup` for assignee picker | yes/no | ★ Yes (any authenticated user; id+name only) |
| Q7 | Primary key type | int / Guid | ★ `int` identity (Guid if you expect cross-system merges) |
| Q8 | Pagination on task list | yes/no | ★ Yes (page, pageSize; returns total) |
| Q9 | E2E tool | Playwright / Cypress | ★ Playwright |
| Q10 | .NET / Next.js versions | — | ★ Latest LTS .NET installed; current stable Next.js |
| Q11 | JWT lifetime | — | ★ 60 min access token, no refresh token (re-login) |
| Q12 | Task fields limits | — | ★ Title 1–200, Description 0–4000 |
| Q13 | Unassigned tasks | allowed / not | ★ Not allowed (spec: "must be assigned to an existing user") |
| Q14 | Concurrent edit protection (rowversion) | yes/no | ★ Defer; last-write-wins, ModifiedDate updated |

## 10. Delivery Phases and Approval Gates

| Phase | Output | Gate |
|-------|--------|------|
| 1. Requirements (**current**) | These 7 docs | **You approve + answer §9** |
| 2. Architecture design | Solution/folder layout, layering, ADRs, API contract (OpenAPI draft), DB schema/ERD, `CLAUDE.md` | Approval |
| 3. Backend foundation | Solution, EF model, migration, seed, auth | Approval before DB creation / migration apply |
| 4. Backend features + tests | Task APIs, summary SQL, xUnit + integration | Verified test run reported |
| 5. Frontend | Pages, service module, middleware, Jest ×2 | Verified build + tests |
| 6. E2E + hardening | Playwright flows, Acceptance-Criteria walk-through | Each AC marked with evidence |

## 11. Success Criteria

All items in [Acceptance-Criteria.md](Acceptance-Criteria.md) pass, each with recorded evidence (command + real output), and no out-of-scope feature exists in the codebase.
