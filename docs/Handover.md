# Handover — Task Management System

Status date: 2026-12-12. Branch: `feature/scaffold`. Acceptance evidence: `docs/requirements/Acceptance-Criteria.md`.

## Implementation summary
- **Backend:** ASP.NET Core 10 Web API, layered Api → Application → Domain, Infrastructure for EF Core, JWT and seeding. JWT bearer (60 min), `PasswordHasher<T>`, resource-based task permissions, ProblemDetails errors, login rate limiting.
- **Database:** SQL Server via EF Core Code First. Migrations: `InitialCreate`, `AddDefaultProjectProtectionTrigger`. One seeded default project (filtered unique index); soft delete via query filter; summary via parameterized raw SQL.
- **Frontend:** Next.js 16 App Router. Browser talks only to the `/bff/*` proxy; the JWT stays in an HttpOnly cookie. Pages: `/login`, `/register`, `/dashboard`, `/tasks`, `/users/create` (Admin).
- **Tests:** 121 unit + 142 integration (xUnit, throw-away SQL Server DB) + 8 Jest tests (2 components). No Playwright E2E.

## Known gaps and decisions needed
1. No E2E suite (AC-50). Browser journeys (AC-37, 39, 42, 43) are unverified. Needs approval to install `@playwright/test` + Chromium.
2. No test for task creation when no default project exists (AC-31).
3. `npm run format:check` fails on `src/frontend/styles/globals.css`.
4. Updating a task whose unchanged assignee was later deactivated succeeds (documented in code, pinned by a test). Confirm this is intended.
5. Open items in `docs/reviews/Implementation-Review-2026-12-12.md` (rate limiter behind the BFF shares one IP partition; `JwtTokenService` lives in Api) — check their status before release.
6. Anonymous `/projects` redirects to login rather than 404 (404 once signed in).

## Git handover checklist
- [ ] On `feature/scaffold`; `git status` clean (no `bin/`, `obj/`, `node_modules/`, `.next/`, `.env.local`, `.local/`).
- [ ] `dotnet build TaskManagement.sln` — 0 warnings, 0 errors.
- [ ] `dotnet test TaskManagement.sln` — all green.
- [ ] `cd src/frontend; npm run lint; npm run typecheck; npm test; npm run build` — all green.
- [ ] Fix or accept the `format:check` failure.
- [ ] `dotnet ef migrations has-pending-model-changes` — none; migrations reviewed as SQL (`docs/database/InitialCreate.sql`).
- [ ] No secrets in the diff (`Jwt__SigningKey`, passwords, `dev-seed-credentials.txt`).
- [ ] Decide on the gaps above, then open a PR to `main` (nothing is pushed yet; push and merge need your approval).
- [ ] PR description: what, why, verification commands and results, risks, approvals (migrations, dependencies).
