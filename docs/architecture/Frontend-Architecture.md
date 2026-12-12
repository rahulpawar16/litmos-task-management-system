# Frontend Architecture

Next.js (App Router) + React + TypeScript (`strict`) + CSS Modules. Lives in `src/frontend`, separate from the API.

## 1. Responsibilities

| Does | Does not |
|------|----------|
| Render pages, navigate, manage forms | Decide permissions (only *reflects* them) |
| Usability validation (required, length, email format) | Re-implement business rules (assignee must be active, project resolution, classification) |
| Call the API via one service layer | Call `fetch` anywhere else |
| Show/hide UI by role returned from `/api/auth/me` | Decode or store the JWT |

Server is source of truth: every form shows server-returned field errors; client checks are only a convenience.

## 2. Folder Structure

```
src/frontend/
├─ app/
│  ├─ (auth)/login/page.tsx, register/page.tsx          public, centered layout
│  ├─ (app)/layout.tsx                                   authenticated shell (nav, sign-out)
│  ├─ (app)/dashboard/page.tsx
│  ├─ (app)/tasks/page.tsx, create/page.tsx, [id]/page.tsx, [id]/edit/page.tsx
│  ├─ (app)/users/create/page.tsx
│  ├─ bff/auth/login/route.ts, logout/route.ts          sets/clears cookie
│  ├─ bff/[...path]/route.ts                            generic proxy → backend
│  ├─ layout.tsx, globals via styles/, not-found.tsx, error.tsx
├─ middleware.ts                                        route gating
├─ components/                                          shared UI: Button, FormField, Spinner, ErrorMessage, EmptyState, Pagination, ConfirmDialog, Nav
├─ features/
│  ├─ auth/       components (LoginForm, RegisterForm), hooks (useCurrentUser)
│  ├─ users/      components (AddUserForm)
│  ├─ tasks/      components (TaskForm, TaskTable, TaskFilters, StatusBadge, PriorityBadge, ProjectTypeBadge, TaskDetail), hooks (useTasks, useTask)
│  └─ dashboard/  components (SummaryCard, PriorityBreakdown, ClassificationBreakdown), hooks (useSummary)
├─ services/      apiClient.ts (only fetch), authService.ts, userService.ts, taskService.ts, dashboardService.ts, errors.ts
├─ hooks/         useAsync, useQueryParams (generic only)
├─ types/         api.ts (mirrors API DTOs), enums.ts
├─ utils/         format.ts (dates), validation.ts (UX-only helpers)
└─ styles/        tokens.css (colors, spacing), reset.css, utilities.css
```

**Not created:** any `projects` route, component, service, or type; any user list/edit/delete UI. No project id appears anywhere in the frontend; `projectType` is displayed read-only.

## 3. Service Layer (single API module)

`services/apiClient.ts` is the only code that calls `fetch`. It:
1. Targets same-origin `/bff/...` (never the backend URL — that is a server-only env var).
2. Sends `credentials: 'same-origin'`, `Content-Type: application/json`, and `X-CSRF: 1` on non-GET requests (see Authentication-Architecture.md).
3. Parses success JSON and normalises failures into `ApiError { status, code, message, fieldErrors, traceId }` from ProblemDetails.
4. On **401**: clears client state and navigates to `/login?returnUrl=…` (once, guarded against loops).
5. Handles network errors/timeouts (AbortController, 15 s) into a friendly `ApiError`.

Feature services (`taskService.getTasks(query)`, `createTask(dto)`, …) are thin typed functions over `apiClient`; components/hooks never build URLs themselves. Axios is not used; `fetch` is sufficient.

## 4. Data Fetching and State

- Pages are thin server components that render client feature components; data is fetched **client-side** through hooks (`useTasks`, `useSummary`) that call services via `/bff`. One code path, no duplicated server/client clients, token never touches client code.
- Trade-off accepted: no server-rendered data in first paint; loading skeletons cover it. Revisit only if needed.
- No global state library. URL query string is the state for list filters/sort/page (shareable, back-button safe). Current user from `useCurrentUser` (fetches `/api/auth/me`, cached in a context provider in the authenticated layout).
- Mutations: call service → on success navigate/refetch; errors → inline `fieldErrors` or banner.

## 5. Route Protection

`middleware.ts` (matcher excludes `_next`, static, `/bff`):
- No session cookie or cookie expired → redirect to `/login?returnUrl=<path>`.
- Session cookie present and path is `/login` or `/register` → redirect to `/dashboard`.
- Middleware cannot verify the JWT (secret is backend-only) — it is an *optimistic gate for UX*. Real enforcement is the API returning 401/403.
- `/users/create`: the page checks `currentUser.role`; non-Admin sees a Forbidden view (UI only; API returns 403 regardless).

## 6. Page Behaviour Summary

| Route | Component(s) | API calls |
|-------|--------------|-----------|
| `/login` | `LoginForm` | `POST /bff/auth/login` |
| `/register` | `RegisterForm` | `POST /api/auth/register` → redirect to `/login` |
| `/dashboard` | summary cards | `GET /api/tasks/summary` |
| `/tasks` | `TaskFilters`, `TaskTable`, `Pagination` | `GET /api/tasks?...` |
| `/tasks` (New task modal, `?new=1`) | `TaskForm` in a modal (no project field), assignee select | `GET /api/users/lookup`, `POST /api/tasks` |
| `/tasks/[id]` | `TaskDetail`, status control, delete dialog | `GET`, `PATCH …/status`, `DELETE` |
| `/tasks/[id]/edit` | `TaskForm` prefilled | `GET`, `PUT` |
| `/users/create` | `AddUserForm` | `POST /api/users` |

Action visibility (edit/delete buttons) is derived from permission hints returned in the task response (`permissions: { canEdit, canDelete }`) so the frontend does **not** duplicate the rule (see API-Contracts.md).

## 7. UI Conventions

- CSS Modules per component; shared tokens in `styles/tokens.css`; mobile-first, breakpoints 640/1024.
- Status/priority badges use text + color (not color alone).
- Forms: label + error text wired with `aria-describedby`; disabled submit while pending; preserves input on failure.
- Every data view implements loading, error (with retry) and empty states.

## 8. Frontend Tests

- Jest + React Testing Library, config via `next/jest`. **Two component test files:** `StatusBadge` (renders correct label/class per status) and `TaskForm` (required-field messages, submits typed payload, renders server field errors).
- Playwright E2E lives in `tests/e2e`.

## 9. Environment Variables (server-only)

`BACKEND_BASE_URL`, `SESSION_COOKIE_NAME` (default `tm_session`). Nothing secret is prefixed `NEXT_PUBLIC_`.
