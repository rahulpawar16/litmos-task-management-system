---
paths:
  - "src/backend/TaskManagement.Api/**"
  - "src/backend/TaskManagement.Application/**"
  - "src/backend/TaskManagement.Infrastructure/Security/**"
  - "src/frontend/middleware.ts"
  - "src/frontend/app/bff/**"
  - "src/frontend/features/auth/**"
  - "src/frontend/services/**"
---

# Authentication and security rules

Reference: `docs/architecture/Authentication-Architecture.md`. Permission matrix: `docs/requirements/User-Roles-and-Permissions.md`.

## Secrets
- **Never expose secrets**: no JWT key, passwords, connection-string passwords or tokens in source, tests, docs, logs, error messages, or `NEXT_PUBLIC_*`. Use `dotnet user-secrets` (dev) / environment variables. Do not read or edit `.env*` or `secrets.json` (blocked by settings).
- Seed/demo/bootstrap passwords come from configuration secrets; never commit real credentials.

## JWT (backend)
- HS256, key ≥ 32 bytes from `Jwt:SigningKey` (fail fast at startup if missing/short); validate issuer, audience, lifetime, signature; skew ≤ 30 s; 60-minute lifetime; no refresh tokens.
- Claims: `sub`, `email`, `name`, `role`, `jti`. `OnTokenValidated` loads `IsActive`; inactive → reject (401).
- Password hashing only through `IPasswordHasher` (`PasswordHasher<User>`); policy ≥8 chars with upper, lower, digit, ≤128. Never roll custom crypto; never store or log plaintext.

## Authorization
- **Never bypass backend authorization.** Every endpoint except register/login/health is authorized by default; Admin-only via policy `AdminOnly`; task edit/status/delete via `TaskPermissions` (creator/assignee/Admin; creator/Admin).
- Role is never accepted from clients; Admin exists only via seeding/bootstrap.
- Frontend hides actions using server-provided `permissions`; the API remains authoritative.

## Transport (frontend)
- JWT only in an `HttpOnly; SameSite=Lax; Secure` (non-dev) cookie set by the Next.js route handler; never in JS-accessible storage or response bodies to the browser.
- BFF: cookie → `Authorization: Bearer`; allow-list path prefix; strip hop-by-hop headers; require `X-CSRF` and matching `Origin` on non-GET/HEAD; clear cookie on 401; logout = clear cookie.
- Middleware gate is optimistic only.

## Hardening
- Rate-limit `register`/`login` (built-in limiter). Generic login errors. HTTPS redirect/HSTS outside Development. No CORS (API is not browser-facing).
- Parameterized SQL only. No string-built queries. Validate all input server-side.
- Do not log request bodies for auth endpoints; log outcomes with user id only.
