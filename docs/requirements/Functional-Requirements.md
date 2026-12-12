# Functional Requirements

Items marked **[A#/Q#]** depend on an open decision in [PRD.md §9](PRD.md). Defaults shown are the recommendations.

## 1. Authentication and Users

| ID | Requirement |
|----|-------------|
| FR-AUTH-01 | `POST /api/auth/register` creates a user from FullName, Email, Password. Role is forced to `User`, `IsActive = true`; any client-supplied role is ignored/rejected. [A2] |
| FR-AUTH-02 | `POST /api/auth/login` (Email, Password) returns a signed JWT + basic user info if credentials are valid and `IsActive = true`. Failure returns a generic 401 (no account enumeration). |
| FR-AUTH-03 | `GET /api/auth/me` returns the current user (Id, FullName, Email, Role) from the token. |
| FR-AUTH-04 | `POST /api/users` (add additional user): FullName, Email, Password; creates active `User`. Admin only. [A3] |
| FR-AUTH-05 | `GET /api/users/lookup` returns active users (Id, FullName) for the assignee dropdown. Authenticated. [Q6] |
| FR-AUTH-06 | Passwords hashed with a salted, adaptive hash; plaintext never stored, logged, or returned. |
| FR-AUTH-07 | Email unique, case-insensitive; duplicate → 409 with validation problem details. |
| FR-AUTH-08 | Inactive users cannot log in and tokens of users who become inactive are rejected on use (active check per request or short lifetime — decided in architecture). |
| FR-AUTH-09 | No endpoint for editing/deleting/listing users (beyond lookup). |

## 2. Tasks

| ID | Requirement |
|----|-------------|
| FR-TASK-01 | `GET /api/tasks` — list non-deleted tasks, with filter, sort, paging (below). Returns DTOs incl. assignee name, creator name, project type. |
| FR-TASK-02 | `GET /api/tasks/{id}` — single non-deleted task; 404 if missing or soft-deleted. |
| FR-TASK-03 | `POST /api/tasks` — body: Title, Description, Status, Priority, AssignedToUserId. Backend sets `ProjectId` = default project, `CreatedByUserId` = JWT user, dates = UTC now. No `projectId` accepted. |
| FR-TASK-04 | `PUT /api/tasks/{id}` — update Title, Description, Status, Priority, AssignedToUserId. Sets `ModifiedDate`. Cannot change Project, Creator, CreatedDate. [A6] |
| FR-TASK-05 | `PATCH /api/tasks/{id}/status` — body: Status only. Sets `ModifiedDate`. [A6] |
| FR-TASK-06 | `DELETE /api/tasks/{id}` — soft delete (`IsDeleted = true`, `ModifiedDate` updated); 204. Idempotent-safe: second call → 404. [A7] |
| FR-TASK-07 | Assignee must exist and be active at creation and whenever the assignee changes; else 400 validation error. |
| FR-TASK-08 | Status, Priority validated as defined enum values (reject numeric out-of-range and unknown strings); enums serialised as strings. |
| FR-TASK-09 | Title required (1–200), Description optional (≤4000), trimmed. [Q12] |

### 2.1 Filtering (query string, combinable with AND)
| Param | Behaviour |
|-------|-----------|
| `status` | one enum value |
| `priority` | one enum value |
| `assignedToUserId` | user id (`me` shortcut optional, resolved server-side) |
| `projectType` | `Billable` / `NonBillable` (via task → project join) |

Invalid values → 400. No match → 200 with empty list.

### 2.2 Sorting and paging
| Param | Values | Default |
|-------|--------|---------|
| `sortBy` | `createdDate`, `title`, `priority` | `createdDate` |
| `sortDir` | `asc`, `desc` | `desc` |
| `page`, `pageSize` | ≥1; pageSize ≤100 | 1, 20 |

Priority sorts by severity order (Low<Medium<High<Critical), not alphabetically. Ties broken by Id for stable paging. Implemented with LINQ. [Q8]

## 3. Default Project

| ID | Requirement |
|----|-------------|
| FR-PROJ-01 | Exactly one `IsDefault = true` project created by seeding, with configurable `ProjectType` (seed config; default `Billable`). |
| FR-PROJ-02 | Backend service `GetDefaultProjectAsync()` is the only way task creation obtains a project; frontend never knows project IDs. |
| FR-PROJ-03 | If no default project exists, task creation fails with a clear 500-class/ProblemDetails error and an error log (misconfiguration), never silently creating one. |
| FR-PROJ-04 | No API or UI to create, edit, list or delete projects. Service-layer and DB-level guards prevent deleting/soft-deleting/un-defaulting the default project. |
| FR-PROJ-05 | Task DTOs expose `projectType` (read-only) so the UI can show the classification. |

## 4. Summary and Dashboard

`GET /api/tasks/summary` — authenticated; implemented with **parameterized raw SQL** (`FromSqlInterpolated`/`SqlQuery` or `ADO` command with parameters — never string concatenation), excluding `IsDeleted = 1`.

Response:

```json
{
  "totalActive": 0,
  "byStatus": { "backlog": 0, "toDo": 0, "inProgress": 0, "done": 0 },
  "byPriority": { "low": 0, "medium": 0, "high": 0, "critical": 0 },
  "byProjectType": { "billable": 0, "nonBillable": 0 },
  "assignedToMe": 0
}
```

Missing buckets return 0. `assignedToMe` uses the JWT user id as a SQL parameter.

Dashboard (`/dashboard`) renders: total active, To Do, In Progress, Completed (and Backlog [Q1]), counts by priority, counts by Billable/NonBillable, tasks assigned to me; with loading, error and empty states.

## 5. Frontend Pages

| Route | Purpose | Access |
|-------|---------|--------|
| `/login` | Email + password; sets session cookie | Public (redirect to `/dashboard` if signed in) |
| `/register` | Self-registration form | Public [A2] |
| `/dashboard` | Summary tiles | Authenticated |
| `/tasks` | List with filter/sort/paging; link to create/detail | Authenticated |
| `/tasks` (modal, `?new=1`) | Create-task form in a modal on the list page (no project field); no separate `/tasks/create` route | Authenticated |
| `/tasks/[id]` | Detail, quick status change, delete (if permitted) | Authenticated |
| `/tasks/[id]/edit` | Edit form | Authenticated + permitted [A6] |
| `/users/create` | Simple add-user form | Admin [A3] |

Not created: `/projects*`, user list/edit/delete pages.

| ID | Frontend requirement |
|----|----------------------|
| FR-UI-01 | Next.js middleware gates all routes except `/login`, `/register` using the session cookie; unauthenticated → `/login?returnUrl=…`. |
| FR-UI-02 | A single API service module owns base URL, auth header from session, JSON handling, error normalisation, and 401 handling (clear session → login). No component calls `fetch` directly. |
| FR-UI-03 | Authenticated layout with nav (Dashboard, Tasks, New task, Add user [Admin only]) and sign-out. |
| FR-UI-04 | Every data view has loading, error, and empty states; forms show field-level validation from server problem details. |
| FR-UI-05 | Responsive layout (≥320px) using standard CSS / CSS Modules; keyboard-accessible controls and labelled inputs. |
| FR-UI-06 | Reusable components (e.g., `TaskForm`, `TaskTable`, `StatusBadge`, `PriorityBadge`, `FormField`, `Spinner`, `ErrorMessage`). Jest unit tests for exactly two (proposed: `StatusBadge`, `TaskForm`). |
| FR-UI-07 | Role-based UI hides actions the user can't perform, but the backend remains the source of truth. |

## 6. Cross-cutting Backend Behaviour

| ID | Requirement |
|----|-------------|
| FR-SYS-01 | Layered: API (controllers, middleware) → Application (services, DTOs, validators) → Domain (entities, enums) → Infrastructure (EF Core, migrations, seeding). Exact layout decided in Phase 2. |
| FR-SYS-02 | Centralised exception handling middleware returning RFC 7807 `ProblemDetails`; no stack traces outside Development. |
| FR-SYS-03 | Request validation → 400 with per-field errors. |
| FR-SYS-04 | Structured logging (ILogger with message templates); never log passwords, tokens, or hashes. |
| FR-SYS-05 | Swagger/OpenAPI with Bearer auth, enabled in Development. |
| FR-SYS-06 | CORS restricted to the Next.js origin. |

## 7. Seed Data

- ≥2 users (one Admin, one User; passwords from local config, hashed), all active. Optionally one inactive user to demonstrate rules [open].
- Exactly 1 default project (`IsDefault = true`).
- ≥10 tasks: all statuses, all priorities, spread over ≥2 assignees, at least one soft-deleted task to demonstrate exclusion.
- Billable *and* NonBillable data is **not** achievable with one project (see PRD C2); seeded tasks inherit the default project's type.
- Seeding is idempotent and runs in Development/explicit command only; never in production by default.
