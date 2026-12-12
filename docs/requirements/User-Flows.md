# User Flows

Flows assume the recommended defaults in PRD §9. Alt = alternative/error path.

## F1. Register
1. Visitor opens `/register` → enters Full Name, Email, Password.
2. Client-side checks, then service module → `POST /api/auth/register`.
3. Success → account created (role `User`) → redirect to `/login` with success notice (no auto-login, keeps flow simple).
- Alt: duplicate email → field error "Email already registered". Weak password → field error with policy. Server down → generic error banner.

## F2. Login
1. Visitor opens `/login` (or is redirected from a protected page with `returnUrl`).
2. Submits email + password → `POST /api/auth/login`.
3. Next.js route handler stores JWT in HttpOnly cookie → redirect to `returnUrl` or `/dashboard`.
- Alt: wrong credentials *or* inactive account → same generic "Invalid email or password". Rate-limited → "Too many attempts, try later".

## F3. Session gating and expiry
1. Any protected route: middleware checks cookie; missing/expired → `/login?returnUrl=…`.
2. API returns 401 mid-session → service module clears cookie → redirect to `/login`.
3. Sign out → cookie cleared → `/login`.

## F4. View dashboard
1. After login user lands on `/dashboard` → `GET /api/tasks/summary`.
2. Sees: total active, Backlog/To Do/In Progress/Done, by priority, Billable vs NonBillable, assigned to me.
- Alt: loading skeleton; error with retry; zero data → tiles show 0.

## F5. Browse, filter, sort tasks
1. `/tasks` loads page 1 (sorted by created date desc).
2. User picks filters (status, priority, assignee, project type) and sort (created date / title / priority, asc/desc); URL query string reflects state so it is shareable/back-button safe.
3. List refetches; pagination controls shown.
- Alt: no matches → empty state with "Clear filters".

## F6. Create task
1. User clicks "New task" → a create-task modal opens on `/tasks` (no separate route).
2. Form: Title, Description, Status (default ToDo), Priority (default Medium), Assignee (dropdown from lookup; defaults to self). **No project field.**
3. Submit → `POST /api/tasks` → redirect to `/tasks/{id}`.
- Alt: validation errors inline; assignee became inactive → 400 message; network error → banner, form data retained.

## F7. View task detail
1. `/tasks/{id}` → `GET /api/tasks/{id}`; shows all fields, assignee, creator, project type, dates.
2. Actions shown only if permitted: Change status (inline), Edit, Delete.
- Alt: 404 → "Task not found" page (also for soft-deleted).

## F8. Edit task / change status
1. From detail click Edit → `/tasks/{id}/edit` prefilled → `PUT /api/tasks/{id}`; or quick status change → `PATCH /api/tasks/{id}/status`.
2. Success → back to detail with updated ModifiedDate.
- Alt: 403 → "You don't have permission"; 404 → not found.

## F9. Delete task (soft)
1. User clicks Delete → confirmation dialog ("This removes the task from all lists").
2. Confirm → `DELETE /api/tasks/{id}` → redirect to `/tasks` with notice.
- Alt: cancel → no change; 403/404 handled as above.

## F10. Add additional user (Admin)
1. Admin opens `/users/create` from nav (hidden for non-admins; direct URL as `User` → 403 page).
2. Enters Full Name, Email, Password → `POST /api/users`.
3. Success → confirmation shown, form cleared (new user can now log in and appears in assignee lookup).
- Alt: duplicate email → field error.

## F11. Unauthorized/forbidden
- Signed-out user hitting any protected URL → login with return URL.
- Signed-in `User` hitting `/users/create` → forbidden page. `/projects` or any unspecified route → 404.
