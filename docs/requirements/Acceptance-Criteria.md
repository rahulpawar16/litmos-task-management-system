# Acceptance Criteria

Format: Given / When / Then. Each criterion is **verifiable**; "Evidence" is filled during implementation with the actual command and output (no criterion may be marked passed without it).
Test levels: **U** = xUnit unit, **I** = integration, **E** = end-to-end, **J** = Jest, **M** = manual/inspection.

## Authentication & Users
| ID | Criterion | Level |
|----|-----------|-------|
| AC-01 | Given a valid new email and policy-compliant password, when registering, then 201, user stored with role `User`, `IsActive = true`, and `PasswordHash` ≠ password. | U, I |
| AC-02 | Given a register/add-user body containing `"role":"Admin"`, then the created user's role is still `User`. | I |
| AC-03 | Given an existing email (any letter case), when registering, then 409/400 with a field error. | I |
| AC-04 | Given valid credentials of an active user, when logging in, then 200 with a JWT containing user id, role, expiry. | I |
| AC-05 | Given wrong password, unknown email, or inactive user, then 401 with the same generic message. | I |
| AC-06 | Given no/invalid/expired token, when calling any protected endpoint, then 401. | I |
| AC-07 | Given a valid token, `GET /api/auth/me` returns the caller's id, name, email, role and no password data. | I |
| AC-08 | Given role `User`, when `POST /api/users`, then 403 [A3]; given `Admin`, then 201. | I |
| AC-09 | The assignee lookup returns only active users with id and name. | I |

## Tasks
| ID | Criterion | Level |
|----|-----------|-------|
| AC-10 | Given valid input without any project field, when creating a task, then 201 and the task's `ProjectId` equals the default project's id. | I |
| AC-11 | Given a body with `projectId` or `createdByUserId`, then those values are ignored; creator = token user. | I |
| AC-12 | Given a nonexistent or inactive assignee, when creating/updating, then 400 and nothing persisted. | U, I |
| AC-13 | Given a task assigned to self, and another assigned to a different active user, both create successfully. | I |
| AC-14 | Given an invalid Status/Priority (unknown string, out-of-range number), then 400 with field error. | U, I |
| AC-15 | Given empty title or title >200 chars, then 400. | U, I |
| AC-16 | `GET /api/tasks/{id}` returns the task with assignee/creator names and project type; 404 for unknown or soft-deleted. | I |
| AC-17 | `PUT` updates allowed fields and changes `ModifiedDate`; `ProjectId`, `CreatedByUserId`, `CreatedDate` unchanged. | I |
| AC-18 | `PATCH …/status` changes only status (+ `ModifiedDate`). | I |
| AC-19 | `DELETE` sets `IsDeleted`; row remains in the DB; task vanishes from list, get-by-id and summary; second delete → 404. | I |
| AC-20 | A `User` who is neither creator nor assignee gets 403 on update; Admin succeeds [A6]. | I |
| AC-21 | A non-creator `User` gets 403 on delete; creator and Admin succeed [A7]. | I |

## Filtering, Sorting, Paging
| ID | Criterion | Level |
|----|-----------|-------|
| AC-22 | Filter by each of status, priority, assignedToUserId, projectType returns only matching non-deleted tasks. | I |
| AC-23 | Combined filters apply as AND. | I |
| AC-24 | Sort by createdDate, title, priority in both directions; priority sorts Low<Medium<High<Critical. | I |
| AC-25 | Invalid filter/sort value → 400. Empty result → 200 with empty list and total 0. | I |
| AC-26 | `pageSize` > 100 rejected/clamped; paging returns correct total and non-overlapping pages. | I |

## Default Project
| ID | Criterion | Level |
|----|-----------|-------|
| AC-27 | After seeding, exactly one project exists with `IsDefault = true` and a valid `ProjectType`. Re-running seed creates no duplicates. | I, M |
| AC-28 | A second `IsDefault = true` project cannot be inserted (DB unique index test). | I |
| AC-29 | No route exists under `/api/projects`; the frontend has no `/projects*` page (404). | I, E |
| AC-30 | The service layer refuses delete/un-default of the default project (unit test of guard). | U |
| AC-31 | With no default project present, task creation returns a clear error and logs it; no project is auto-created. | U, I |
| AC-32 | The frontend source contains no hard-coded project id. | M (grep) |

## Summary & Dashboard
| ID | Criterion | Level |
|----|-----------|-------|
| AC-33 | `GET /api/tasks/summary` returns totals matching a known seeded dataset, including `assignedToMe` for the caller. | I |
| AC-34 | Soft-deleted tasks are excluded from every summary figure. | I |
| AC-35 | The summary implementation uses parameterized raw SQL (no LINQ aggregation, no string concatenation) — verified by code review and by a test passing a hostile user-id-style input. | M, I |
| AC-36 | `/api/tasks/summary` is not captured by the `{id}` route. | I |
| AC-37 | Dashboard displays all required figures with loading, error and zero states. | E, M |

## Frontend
| ID | Criterion | Level |
|----|-----------|-------|
| AC-38 | Unauthenticated access to `/dashboard`, `/tasks*`, `/users/create` redirects to `/login` with return URL; after login user returns there. | E |
| AC-39 | Task create form has no project field; submit creates task and navigates to its detail page. | E |
| AC-40 | `User` role does not see "Add user" nav and receives a forbidden view at `/users/create`. | E |
| AC-41 | All API calls go through the single service module (grep shows no other `fetch(`/`axios` usage). | M |
| AC-42 | 401 from API logs the user out and redirects to `/login`. | E |
| AC-43 | Layout is usable at 360 px width and at desktop width without horizontal scrolling. | M |
| AC-44 | Jest: exactly two component test files, both passing. | J |

## Seed & Data
| ID | Criterion | Level |
|----|-----------|-------|
| AC-45 | Seed yields ≥2 users, 1 default project, ≥10 tasks spanning all statuses, all priorities, ≥2 assignees; contains no real credentials; passwords come from local config. | I, M |
| AC-46 | Migrations create FKs (Task→Project, Task→User ×2), unique email index, restrict delete behaviour. | M (schema inspection) |

## Cross-cutting / Process
| ID | Criterion | Level |
|----|-----------|-------|
| AC-47 | Errors return ProblemDetails; no stack traces outside Development. | I |
| AC-48 | Swagger UI lists all endpoints with Bearer auth in Development. | M |
| AC-49 | Logs are structured and contain no passwords/tokens/hashes. | M |
| AC-50 | `dotnet build`, `dotnet test`, `npm run build`, `npm test`, and the E2E suite each run green; results (counts and real output) are recorded below. | All |
| AC-51 | No package outside the approved list is installed; no Dapper/MongoDB. | M |
| AC-52 | Every claim of completion in a phase report cites the command run and its result. | Process |

## Evidence Log (filled during implementation)
| AC | Command run | Result | Date |
|----|-------------|--------|------|
| — | — | — | — |
| AC-01, 02, 03, 04, 05, 07 | `dotnet test tests/TaskManagement.IntegrationTests --filter "FullyQualifiedName~AuthEndpointTests"` (throw-away DB, WebApplicationFactory) | Passed 15, Failed 0, Skipped 0 (I level only; AC-01 U level not run here) | 2026-12-12 |
| AC-02, 08, 09 | `dotnet test tests/TaskManagement.IntegrationTests --filter "FullyQualifiedName~UsersEndpointTests"` | Passed (part of full run below: 142/142) | 2026-12-12 |
| AC-06, 29 (API 404 only), 47 (ProblemDetails shape only) | `dotnet test tests/TaskManagement.IntegrationTests --filter "FullyQualifiedName~AuthorizationTests"` | Passed (part of full run: 142/142); no-token, expired, bad-signature, malformed, inactive-user and unknown-user tokens all 401 on all 10 protected endpoints | 2026-12-12 |
| AC-10..21 | `dotnet test tests/TaskManagement.IntegrationTests --filter "FullyQualifiedName~TaskEndpointTests"` | Passed (part of full run: 142/142) | 2026-12-12 |
| AC-19, 22..26, 16 (NonBillable) | `dotnet test tests/TaskManagement.IntegrationTests --filter "FullyQualifiedName~TaskListTests"` | Passed (part of full run: 142/142) | 2026-12-12 |
| AC-33, 34, 35 (I part; M code review not done by QA), 36 | `dotnet test tests/TaskManagement.IntegrationTests --filter "FullyQualifiedName~TaskSummary"` | Passed (part of full run: 142/142) | 2026-12-12 |
| Rate limiting (not an AC) | `dotnet test tests/TaskManagement.IntegrationTests --filter "FullyQualifiedName~RateLimitTests"` | Passed: 4th login in the window returns 429 `rate_limited` with Retry-After | 2026-12-12 |
| AC-50 (backend portion only) | `dotnet test TaskManagement.sln` | UnitTests: Passed 14, Failed 0, Skipped 0. IntegrationTests: Passed 142, Failed 0, Skipped 0. No `TaskManagement_Test_*` databases left. npm/E2E not run | 2026-12-12 |
| AC-01..26, 33..36, 47 (U+I) | `dotnet test TaskManagement.sln` after adding Application unit tests | UnitTests: Passed 121, Failed 0, Skipped 0. IntegrationTests: Passed 142, Failed 0, Skipped 0 | 2026-12-12 |
| AC-44 | `cd src/frontend; npm test` | 2 suites, 8 tests passed, 0 failed | 2026-12-12 |
| Build / static checks | `dotnet build TaskManagement.sln`; `npm run lint`; `npm run typecheck`; `npm run build`; `dotnet ef migrations has-pending-model-changes` | 0 warnings, 0 errors; lint and typecheck clean; 11 routes built; no pending model changes. `npm run format:check` **fails** on `styles/globals.css` (formatting only) | 2026-12-12 |
| AC-29, 36, 38, 40, 48 (partial, smoke) | Ran API (`:5080`) and web (`:3000`); curl: health 200; anonymous `/dashboard` 307 to `/login?returnUrl=%2Fdashboard`; `/api/projects` and `/projects` 404 when signed in; User on `POST /api/users` 403; User on `/users/create` shows forbidden; `/openapi/v1.json` 200 and `/swagger/index.html` 200 | As listed. Anonymous `/projects` redirects to login (404 only after sign-in) | 2026-12-12 |
| AC-32, 41 (M, grep) | `git grep` for `projectId` in `src/frontend`; `git grep "fetch("` | No project id. `fetch` only in `services/apiClient.ts` and the server-side BFF proxy `app/bff/_lib/bff.ts` | 2026-12-12 |
| AC-33, 45 (live DB) | Signed in as seeded users against `TaskManagement_Dev`; `GET /api/tasks/summary` | 13 tasks across all statuses/priorities; counts consistent | 2026-12-12 |

## Final validation status (2026-12-12)
**Met (automated evidence):** AC-01..26, 27, 28, 33..36, 44, 47. **Met (smoke or grep only):** AC-29, 32, 38 (redirect only), 40, 41, 45, 46 (migrations + DB layer tests), 48 (endpoints respond).
**Not verified:** AC-30 (guard tested at entity/DB level, not service level), **AC-31 (no test for missing default project)**, AC-37, AC-39, AC-42, AC-43 (need a browser/E2E run), AC-35 code-review part, AC-49 (log content not inspected), AC-52 (process).
**Not met:** AC-50 — no Playwright E2E suite exists (install declined by the user); `npm run format:check` fails on `styles/globals.css`.
