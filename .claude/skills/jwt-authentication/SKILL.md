---
name: jwt-authentication
description: Implement or review JWT bearer authentication, password hashing, role/policy authorization, inactive-user checks, and the Next.js HttpOnly-cookie BFF token transport with CSRF protection. Use for any login, register, token, middleware or authorization work.
---

# JWT authentication

Reference: `docs/architecture/Authentication-Architecture.md`.

## Backend steps
1. `JwtOptions` (Issuer, Audience, AccessTokenMinutes=60, SigningKey from user-secrets/env) with `ValidateOnStart`; key ≥ 32 bytes or fail fast.
2. `ITokenService` in Application; `JwtTokenService` in `Infrastructure/Security`: claims `sub,email,name,role,jti`; HS256.
3. `AddAuthentication().AddJwtBearer`: validate issuer, audience, lifetime, signature; skew ≤30 s; `OnTokenValidated` loads `IsActive` → fail if inactive.
4. Fallback authorization policy = authenticated user; `[AllowAnonymous]` only on register/login/health; policy `AdminOnly` for `POST /api/users`.
5. `IPasswordHasher` adapter over `PasswordHasher<User>`; enforce policy (≥8, upper, lower, digit, ≤128); generic `invalid_credentials` on any login failure; rate limiter on auth endpoints.
6. `ICurrentUser` from claims; resource checks in `TaskPermissions`.

## Frontend steps (BFF)
1. `app/bff/auth/login/route.ts`: call API login, set cookie `HttpOnly; SameSite=Lax; Path=/; Secure` (non-dev), `Max-Age` = token lifetime; respond with user only (never the token).
2. `app/bff/[...path]/route.ts`: cookie → `Authorization: Bearer`; allow-list `/api/`; require `X-CSRF` + matching `Origin` on non-GET/HEAD; clear cookie on 401.
3. `logout/route.ts` clears the cookie. `middleware.ts` gates routes optimistically only.

## Checks before done
- No secret in repo/logs/`NEXT_PUBLIC_*`; no token in browser-readable storage or responses
- Inactive user: login rejected and live token rejected (tests)
- 401/403 behaviour per `User-Roles-and-Permissions.md`; role cannot be set by clients
- `dotnet build`, targeted tests, `npm run lint`/`typecheck` run and reported
