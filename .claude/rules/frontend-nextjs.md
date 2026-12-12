---
paths:
  - "src/frontend/**"
---

# Next.js frontend rules

Reference: `docs/architecture/Frontend-Architecture.md`.

- Next.js **App Router** only. No Pages Router, **no Vite, no React Router**, no other routers.
- Layout: `app/(auth)` (public) and `app/(app)` (authenticated shell). Route files stay thin: compose a feature component, nothing else.
- Required routes only: `/login /register /dashboard /tasks /tasks/[id] /tasks/[id]/edit /users/create` (task creation is a modal on `/tasks`, opened via `?new=1`; there is no `/tasks/create` route). **Never create `/projects*` or user list/edit/delete pages.**
- `middleware.ts` is an optimistic gate (cookie present/expired → `/login?returnUrl=`). It cannot verify the JWT; never treat it as authorization.
- The BFF (`app/bff/**`) is generic and logic-free: cookie → `Authorization: Bearer`, allow-listed `/api/` prefix, CSRF (`X-CSRF` header + Origin check) on non-GET, clears cookie on 401. Never return the access token to the browser.
- Data fetching is client-side through feature hooks that call `services/*`. Do not call `fetch` outside `services/apiClient.ts`. Axios is not approved.
- Server-only env vars (`BACKEND_BASE_URL`, `SESSION_COOKIE_NAME`). Never prefix secrets with `NEXT_PUBLIC_`; the frontend holds no JWT secret.
- Server components by default; add `'use client'` only for state, effects, event handlers or browser APIs.
- Do not duplicate business rules: no permission logic (use `permissions.canEdit/canDelete` from the API), no assignee/project rules, no project id. Client validation is for usability only (required, length, format).
- URL query string is the state for list filter/sort/page.
- Styling: CSS Modules + `styles/tokens.css`; mobile-first (≥320 px); no CSS frameworks or UI kits.
- Every data view: loading, error (with retry), empty states. Accessible: labelled inputs, visible focus, status/priority not conveyed by colour alone.
- New packages need user approval (allow-list: `docs/architecture/System-Architecture.md` §11).
