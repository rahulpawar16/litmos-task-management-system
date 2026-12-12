# Authentication and Security Architecture

## 1. Token Transport Decision (summary of ADR-013)

**HttpOnly cookie holding the backend-issued JWT, with a Next.js route-handler proxy (BFF) that converts cookie → `Authorization: Bearer` for the API.**

- Browser JavaScript never sees the token (no XSS theft, no localStorage).
- The backend remains a standard stateless Bearer-token API (Swagger, integration tests, future clients work unchanged).
- Next.js middleware can read the cookie (it cannot read localStorage).
- Same-origin calls from the browser → no CORS; the API is not browser-facing.

## 2. Login Sequence

```
Browser → POST /bff/auth/login {email,password}
Next route handler → POST {API}/api/auth/login
API: find user by normalized email → active? → verify hash → issue JWT
API → {accessToken, expiresAtUtc, user}
Route handler: Set-Cookie tm_session=<jwt>; HttpOnly; SameSite=Lax; Path=/; Secure(prod); Max-Age=<seconds to expiry>
Route handler → Browser {user}   (token omitted from body)
```

Failure (bad password, unknown email, inactive) → API returns identical 401 `invalid_credentials`; no cookie set.

## 3. Authenticated Request

```
Browser → /bff/api/tasks  (cookie sent automatically)
Proxy: read cookie → add Authorization: Bearer <jwt> → forward to {API}/api/tasks
API: JwtBearer validates signature, issuer, audience, lifetime → OnTokenValidated: IsActive check → controller
```

Proxy rules: forwards only an allow-listed path prefix (`/api/…`), method, JSON body, `Accept`, `X-Request-Id`; strips cookies/hop-by-hop headers; passes status and body through; if cookie is missing → 401 without calling the API.

## 4. JWT

| Item | Value |
|------|-------|
| Algorithm | HS256, signing key ≥ 32 random bytes (`Jwt:SigningKey`) |
| Claims | `sub` (user id), `email`, `name`, `role`, `jti`, `iat`, `exp` |
| Issuer / Audience | `Jwt:Issuer`, `Jwt:Audience` — validated |
| Lifetime | 60 min (`Jwt:AccessTokenMinutes`); clock skew 30 s |
| Refresh | **None.** Expiry → 401 → user logs in again (PRD Q11). Documented limitation. |
| Validation | `ValidateIssuerSigningKey/Issuer/Audience/Lifetime = true`; `RequireSignedTokens`; `alg` fixed |
| Role claim | Used for `[Authorize(Roles/Policy)]`; role cannot change inside a token's life (admin promotion is DB-level and takes effect at next login) |

HS256 is chosen because a single API both issues and validates; RS256 is a documented upgrade path if a second validating service ever appears.

## 5. Inactive Users

- Login rejects `IsActive = false`.
- `OnTokenValidated` loads `IsActive` by user id on every request (indexed PK lookup); inactive → `context.Fail` → 401. So deactivation takes effect immediately even for live tokens.

## 6. Password Hashing

- `PasswordHasher<User>` (Microsoft.Extensions.Identity.Core): PBKDF2 with per-password random salt and embedded iteration count/format version, constant-time verify, supports rehash-on-login (`SuccessRehashNeeded`).
- Hidden behind `IPasswordHasher` in Application; swapping to Argon2/bcrypt later touches only Infrastructure.
- Policy (Q5): ≥8 chars, ≥1 upper, ≥1 lower, ≥1 digit, ≤128 chars. Enforced server-side in the service; frontend shows the same hint text only.
- Plaintext never logged or returned; password fields excluded from request logging.

## 7. Authorization

| Mechanism | Used for |
|-----------|----------|
| `[Authorize]` default on all controllers (fallback policy requires authenticated user) | everything except register/login/health |
| Policy `AdminOnly` | `POST /api/users` (A3) |
| Resource checks in Application (`TaskPermissions`) with `ICurrentUser` | task edit/status (creator, assignee, Admin — A6), delete (creator, Admin — A7) |
| Over-posting guard | DTOs have no role/projectId/createdBy; JSON unknown members ignored |

Responses: 401 unauthenticated, 403 authenticated-but-not-allowed, 404 for missing/soft-deleted. Task responses include `permissions { canEdit, canDelete }` computed by the same `TaskPermissions` so the UI never re-derives rules.

## 8. CSRF

Cookie auth means browsers attach credentials automatically, so mutating BFF calls are protected by layered checks:
1. `SameSite=Lax` — blocks cross-site POST/PUT/PATCH/DELETE cookie sending.
2. BFF requires header `X-CSRF: 1` on every non-GET/HEAD request (cannot be set cross-origin without a CORS preflight, which the BFF never approves).
3. BFF verifies `Origin` (or `Referer`) host equals the app host; mismatch → 403.
4. No state change on GET.
The backend API itself uses Bearer headers only, so it has no CSRF exposure.

## 9. Logout

`POST /bff/auth/logout` (CSRF-checked) → `Set-Cookie` with empty value, `Max-Age=0` → client redirects to `/login`. The JWT is not revocable server-side (stateless); residual window ≤ remaining lifetime of a token that was already stolen — accepted risk R2, mitigated by HttpOnly and short lifetime.

## 10. Protected Frontend Routes

Middleware gating (optimistic) + API enforcement (authoritative). See Frontend-Architecture.md §5. Expired cookie (Max-Age) is dropped by the browser, so middleware redirects naturally; a 401 from the API (e.g., deactivated user) also clears the cookie via the proxy (`Set-Cookie` clear on 401) and redirects.

## 11. Secret Management

| Secret | Dev | Non-dev |
|--------|-----|---------|
| `Jwt:SigningKey` | `dotnet user-secrets` | environment variable / host secret store |
| Bootstrap admin password, demo user password | `dotnet user-secrets` | environment variable (first deployment only) |
| DB credentials | none — Windows auth | n/a (SQL auth password would be a secret) |

Rules: no secrets in `appsettings*.json`, `.env` files committed, or `NEXT_PUBLIC_*`; `.gitignore` covers `.env*`, `secrets.json`; a pre-commit/self-review scan for key patterns before each commit (NFR-SEC-09). Frontend env contains only the backend URL and cookie name.

## 12. Other Hardening

- Rate limit on login/register (10/min/IP, built-in limiter) → 429.
- HTTPS redirection + HSTS outside Development; Next.js security headers (`X-Content-Type-Options`, `Referrer-Policy`, `X-Frame-Options: DENY`, basic CSP).
- Generic auth errors; consistent response timing not engineered (documented, low risk at this scope).
- Email enumeration at registration: duplicate email returns 409 (accepted usability trade-off since registration is public by approved decision A2).
- Login/registration events logged (user id, outcome; never password).

## 13. Bootstrap of the First Admin

`ReferenceDataSeeder` creates one Admin from `Bootstrap:*` secrets **only if no Admin exists**; idempotent; password hashed through the normal hasher. There is no API path to create an Admin.
