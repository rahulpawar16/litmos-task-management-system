# API Contracts

Base path `/api`. JSON, `camelCase`. Enums serialized as **strings** (`JsonStringEnumConverter`, integers rejected). Dates ISO-8601 UTC (`2026-12-12T10:15:30Z`). Browser reaches these via the proxy prefix `/bff` (e.g. `/bff/api/tasks`); contracts below are the backend's.

## 1. Conventions

### 1.1 Error format (RFC 7807 ProblemDetails + extensions)
```json
{
  "type": "https://httpstatuses.io/400",
  "title": "Validation failed",
  "status": 400,
  "code": "validation_failed",
  "detail": "One or more fields are invalid.",
  "errors": { "title": ["Title is required."], "assignedToUserId": ["Assignee must be an active user."] },
  "traceId": "00-4bf92f35..."
}
```
`errors` only for 400 validation. `code` ∈ `validation_failed | invalid_credentials | unauthorized | forbidden | not_found | conflict | rule_violation | rate_limited | server_error`. Stack traces/internal messages never returned outside Development.

### 1.2 Status codes used
200 OK · 201 Created (+`Location`) · 204 No Content · 400 · 401 · 403 · 404 · 409 · 429 · 500.

### 1.3 Pagination (offset, `GET /api/tasks`)
Query `page` (≥1, default 1), `pageSize` (1–100, default 20). Out of range → 400 (not silently clamped). Response envelope:
```json
{ "items": [ ... ], "page": 1, "pageSize": 20, "totalCount": 57, "totalPages": 3 }
```
Stable order: requested sort, then `Id` as tiebreaker. Offset paging chosen for simplicity (UI needs page numbers); keyset is a later option if lists reach very large sizes.

### 1.4 Auth
`Authorization: Bearer <jwt>` on every endpoint except `register`, `login`, `/health`.

---

## 2. Authentication

### POST /api/auth/register — anonymous, rate-limited
Request `RegisterRequest`
| Field | Type | Rules |
|-------|------|-------|
| fullName | string | required, trimmed, 1–100 |
| email | string | required, valid email, ≤256, unique (case-insensitive) |
| password | string | required, 8–128, ≥1 upper, ≥1 lower, ≥1 digit |

Response **201** `UserResponse` + `Location: /api/auth/me`
```json
{ "id": 3, "fullName": "Ada Lovelace", "email": "ada@example.com", "role": "User", "isActive": true, "createdDate": "..." }
```
Errors: 400 validation, 409 `conflict` (email exists), 429. Any `role` property in the body is ignored.

### POST /api/auth/login — anonymous, rate-limited
Request `{ "email": string, "password": string }` (both required).
Response **200** `LoginResponse`
```json
{ "accessToken": "<jwt>", "expiresAtUtc": "...", "user": { UserResponse } }
```
Errors: 401 `invalid_credentials` (wrong password / unknown email / inactive — identical), 400, 429. The BFF removes `accessToken` before replying to the browser.

### GET /api/auth/me — authenticated
**200** `UserResponse`. 401 if token invalid or user inactive.

---

## 3. Users (onboarding only)

### POST /api/users — role `Admin`
Request `CreateUserRequest` — same fields/rules as `RegisterRequest`. Response **201** `UserResponse` (role always `User`, `isActive` true). Errors: 400, 401, 403, 409.

### GET /api/users/lookup — authenticated (assignee picker feed)
Response **200** `UserLookupItem[]` — active users only, ordered by name:
```json
[ { "id": 1, "fullName": "Admin User" }, { "id": 2, "fullName": "Sam Dev" } ]
```
Not a user-management API: no email, role, paging, edit or delete.

---

## 4. Tasks

### TaskResponse
```json
{
  "id": 12,
  "title": "Prepare invoice",
  "description": "…",
  "status": "InProgress",
  "priority": "High",
  "projectType": "Billable",
  "assignedTo": { "id": 2, "fullName": "Sam Dev" },
  "createdBy":  { "id": 1, "fullName": "Admin User" },
  "createdDate": "...", "modifiedDate": "...",
  "permissions": { "canEdit": true, "canDelete": false }
}
```
No `projectId` and no `isDeleted` are exposed. `projectType` is the classification (Billable/NonBillable) derived from the task's project. `permissions` are computed server-side for the caller.

### GET /api/tasks — authenticated
Query parameters (all optional, combined with AND):
| Param | Type / values | Notes |
|-------|---------------|-------|
| status | `Backlog\|ToDo\|InProgress\|Done` | case-insensitive names |
| priority | `Low\|Medium\|High\|Critical` | |
| assignedToUserId | int | |
| assignedToMe | bool | convenience for dashboard link; sending both this and `assignedToUserId` → 400 |
| projectType | `Billable\|NonBillable` | join to project |
| sortBy | `createdDate\|title\|priority` | default `createdDate` |
| sortDir | `asc\|desc` | default `desc` |
| page, pageSize | int | §1.3 |

Response **200** `PagedResponse<TaskResponse>`. Soft-deleted never returned. Invalid values → 400 with field error naming the parameter. Priority sort order is severity (Low<Medium<High<Critical), implemented via explicit CASE mapping.

### GET /api/tasks/{id:int} — authenticated
**200** `TaskResponse`; **404** when missing or soft-deleted. (Route constraint `:int` ensures `summary` is never captured as an id.)

### POST /api/tasks — authenticated
Request `CreateTaskRequest`
| Field | Type | Rules |
|-------|------|-------|
| title | string | required, trimmed, 1–200 |
| description | string? | ≤4000, optional |
| status | enum | required; valid name |
| priority | enum | required; valid name |
| assignedToUserId | int | required; must exist **and be active** (self allowed) |

Server sets: `ProjectId` (default project via service), `CreatedByUserId` (token), dates. Response **201** `TaskResponse` + `Location: /api/tasks/{id}`. Errors: 400 (validation, inactive/nonexistent assignee in `errors.assignedToUserId`), 401. Unknown properties (`projectId`, `createdByUserId`, …) ignored. If no default project exists → **500** `server_error`, logged as critical misconfiguration.

### PUT /api/tasks/{id} — creator, assignee or Admin
Request `UpdateTaskRequest`: same fields and rules as create. Full replacement of editable fields. `ProjectId`, creator and `CreatedDate` immutable. Assignee check applies only when `assignedToUserId` **changed**. Response **200** `TaskResponse`. Errors: 400, 401, 403, 404.

### PATCH /api/tasks/{id}/status — creator, assignee or Admin
Request `{ "status": "Done" }` (required valid enum). Response **200** `TaskResponse`. Errors: 400, 401, 403, 404.

### DELETE /api/tasks/{id} — creator or Admin
Soft delete. **204**. Errors: 401, 403, 404 (including already deleted).

### GET /api/tasks/summary — authenticated
Implemented with parameterized raw SQL, excludes soft-deleted. **200** `TaskSummaryResponse`
```json
{
  "totalActive": 10,
  "byStatus":   { "backlog": 1, "toDo": 3, "inProgress": 3, "done": 3 },
  "byPriority": { "low": 2, "medium": 4, "high": 3, "critical": 1 },
  "byProjectType": { "billable": 10, "nonBillable": 0 },
  "assignedToMe": 4
}
```
All keys always present (zeros included). `totalActive` = all non-deleted tasks.

---

## 5. Health
`GET /health` anonymous → 200 `Healthy` / 503 `Unhealthy`; includes DB connectivity and "exactly one default project" checks. Returns no sensitive detail.

## 6. Endpoint Authorization Matrix
| Endpoint | Anon | User | Admin |
|----------|:--:|:--:|:--:|
| POST auth/register, auth/login | ✔ | ✔ | ✔ |
| GET auth/me, users/lookup, tasks, tasks/{id}, tasks/summary, POST tasks | ✘ | ✔ | ✔ |
| PUT, PATCH status | ✘ | creator/assignee | ✔ |
| DELETE task | ✘ | creator | ✔ |
| POST users | ✘ | ✘ (403) | ✔ |

There are no `/api/projects` endpoints and none for editing/listing/deleting users.

## 7. Versioning
No URL versioning now (single client we own). Breaking changes handled by coordinated deploy; `/api/v1` prefix can be introduced later without redesign.

## 8. Assumptions Added by This Design (not in the PRD)
1. `assignedToMe` filter parameter (needed by the dashboard link).
2. `permissions { canEdit, canDelete }` in task responses so the frontend does not duplicate rules.
3. 400 rather than clamping for out-of-range `pageSize`.
4. Update (PUT) requires the full editable field set.
