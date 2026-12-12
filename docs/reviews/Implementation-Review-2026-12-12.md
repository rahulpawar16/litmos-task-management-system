# Implementation Review - 2026-12-12 (branch feature/scaffold, uncommitted tree)

Verdict: **changes needed** (no blockers; 2 major, several minor).

Scope and limits: read-only review. No Bash tool was available to me, so I did not run `git status`, `git diff`, builds or tests. Nothing here is verified by running code. Files outside the list below were not read, including `TaskRepository`, `TaskMapping`, `AuthService`, `GlobalExceptionHandler`, the frontend `apiClient`, the API-Contracts field-by-field comparison and `types/api.ts`.

## Blockers
None found.

## Major

M1. Rate limiter is useless behind the BFF (all users share one IP).
- `src/backend/TaskManagement.Api/Program.cs:82-84` partitions by `Connection.RemoteIpAddress`. Every browser reaches the API through the Next.js server, so every user shares one partition. Ten logins or registrations per minute across all users, then 429 for everyone. This is also a lockout DoS.
- `src/frontend/app/bff/auth/login/route.ts:9-13` forwards no client address. The API has no `UseForwardedHeaders` (`Program.cs:118-146`). `app/bff/auth/register` was not read, but its pattern is presumably the same.
- Recommendation (no new packages):
  1. The BFF sets `X-Forwarded-For` from the incoming `x-forwarded-for` header, or from the connection address. It does this on login, register and the generic proxy.
  2. The API calls `UseForwardedHeaders` first in the pipeline. `ForwardedHeadersOptions` has `ForwardedHeaders = XForwardedFor` and `KnownProxies` (or `KnownIPNetworks`) set from configuration. The default is loopback only.
  3. Never trust the header from unknown peers.
  4. For login, optionally partition on IP plus normalised email, so one attacker cannot lock out everyone sharing an IP.
- Security smell: a shared partition fails open to a global lockout, and a spoofable header fails open to a bypass. Hence the `KnownProxies` requirement.
- `RateLimitTests` passes only because the test client is a single IP, so it does not cover this.

M2. `JwtTokenService` (and `ITokenService` registration) in Api deviates from the documented layout.
- `src/backend/TaskManagement.Api/Security/JwtTokenService.cs:11-15`. `docs/architecture/Backend-Architecture.md:33,49` and `.claude/rules/backend-dotnet.md` place it in `Infrastructure/Security/`.
- The justification in the code comment is real but narrow. `JsonWebTokenHandler` comes transitively with `Microsoft.AspNetCore.Authentication.JwtBearer`, which only Api references. Moving it would need a package reference in Infrastructure. `Microsoft.IdentityModel.JsonWebTokens` or `System.IdentityModel.Tokens.Jwt` is not on the System-Architecture §11 allow-list, so that needs user approval. Moving it with a JwtBearer reference in Infrastructure would also pull ASP.NET into Infrastructure.
- Dependency direction is still legal (`Api -> Application`, Application owns the interface). No layer rule is broken.
- Judgement: acceptable, but it is a documented-layout deviation, not an ADR text change. No ADR names the folder. Either:
  - (a) the coordinator asks the user to accept it, and I update Backend-Architecture §Infrastructure/§folders to say "JwtTokenService lives in Api/Security (JwtBearer package is Api-only)"; or
  - (b) the user approves the extra package and it moves.
- I recommend (a). It is simpler, and token validation and issuance then sit side by side in Api.
- `AddApplication` in `Api/Extensions/ApplicationServiceCollectionExtensions.cs`: acceptable. Application has no DI package, and registering in the composition root is allowed (`CLAUDE.md` §7). It is also why `ICurrentUser` (HttpContext-based) belongs in Api. No action beyond a one-line doc note.

## Minor

Security
- m1. `Program.cs:58-70`: `TokenValidationParameters` does not pin `ValidAlgorithms = [HS256]`. Practical risk is low with a symmetric key, but pinning is cheap. `IssuerSigningKey` is built from `jwt.SigningKey`, so a short key fails startup via `JwtOptions` `MinLength(32)` + `ValidateOnStart`. That part is good.
- m2. `ActiveUserTokenValidator.cs`: one DB hit per request (acceptable, matches the spec). The role comes from the token, not the DB. Fine today because there is no role-change path. Add a note if one ever appears.
- m3. `app/bff/_lib/bff.ts:26-40`: the Origin check compares `Origin.host` with the `Host` header. It works for same-origin dev and prod. Behind a reverse proxy that rewrites `Host`, every write is rejected. Document it or use `x-forwarded-host` when it comes from a trusted proxy. Cookie flags (HttpOnly, SameSite=Lax, Secure when `NODE_ENV=production`, path `/`, maxAge from `expiresAtUtc`) conform to ADR-013. `secure` follows `NODE_ENV`, not scheme. That matches "non-dev" but breaks `next start` over plain http, so verify when you run it.
- m4. `bff/api/[...path]/route.ts:16-17,38`: traversal handling is sound. Segments are decoded by Next, `.`, `..`, empty and slash/backslash are rejected, `encodeURIComponent` re-encodes each segment, and the prefix is fixed to `/api/`. Header forwarding is correct: only Authorization, Accept, X-Request-Id and Content-Type; cookies and hop-by-hop headers are not forwarded. `upstream.status === 401` clears the cookie. Two nits:
  - `passThrough` (`bff.ts:80-91`) drops `Location` on 201 (the contract says 201 with Location). It only matters if the frontend uses it.
  - Body size is unbounded via `request.text()`.
- m5. `request.nextUrl.search` is forwarded unfiltered. That is fine because the API validates (400).
- m6. Logging: reviewed all `Log*` calls. Only ids, status codes and paths are logged. No passwords, tokens or bodies. `Logging:LogLevel` in Development sets `Microsoft.EntityFrameworkCore.Database.Command` to Information. That logs SQL text and, since EF parameters are hidden unless `EnableSensitiveDataLogging` is on, no parameter values. OK, but do not enable sensitive logging.
- m7. Secrets: no hard-coded signing key or password in `src/` or in the appsettings files (the signing key is absent from `appsettings.json`). The integration tests generate random keys and passwords (`tests/.../Api/ApiFixture.cs:33,35,86`). `src/backend/TaskManagement.Api/.local/dev-seed-credentials.txt` exists. `.gitignore:37` ignores `.local/`, so it is covered. I did not read that file. `.claude/settings.local.json` is ignored (`.gitignore:12`). Confirm with `git status --ignored` that neither shows as tracked or untracked (I could not run it).

Layering and contract
- m8. Layering is otherwise clean (grep): no `EntityFrameworkCore` or `DbContext` token in Api/Application/Domain. Application `csproj` references only Domain. Controllers are thin (bind, one service call, log, return) and have no try/catch. Api references Infrastructure only for composition. `Program.cs` references `AddInfrastructure` only.
- m9. Doc/code name drift: docs and CLAUDE.md say `DefaultProjectService`. Code has `IDefaultProjectProvider` and `DefaultProjectProvider` (Backend-Architecture.md:35 already says Provider). Update CLAUDE.md wording or accept it. The project id never reaches the frontend and is not hard-coded.
- m10. `UsersController.cs:23`: `Location` is `/api/users/{id}`. No such GET endpoint exists, and the rules forbid user get/list. `AuthController.cs:25` uses `/api/auth/me`. Check the contract and align both. If the contract says Location is required, point it at something real or make the contract explicit.
- m11. `TaskService.cs`: the `Enum.IsDefined` checks are redundant, since the converter already rejects unknown names. That is harmless defence in depth. `GetAsync` after every write is one extra query and acceptable.
- m12. Endpoints present: `POST auth/register|login`, `GET auth/me`, `POST users`, `GET users/lookup`, `GET|POST tasks`, `GET tasks/summary`, `GET|PUT|DELETE tasks/{id:int}`, `PATCH tasks/{id:int}/status`, `GET /health`. This is exactly the allowed set. No project endpoints. `[AllowAnonymous]` appears on register/login only, plus health and OpenAPI. `AdminOnly` is on `POST users`. A fallback policy requires authentication, which fits the rules. Role is never in the request DTOs I saw (`Register`, `CreateUser`, `CreateTask` do not bind role or projectId). I did not open the DTO files; this comes from usage in services/controllers and grep. Verify `TaskResponse`, `UserResponse` and `TaskPermissionsResponse` fields against the contract in a follow-up (not done).
- m13. Error codes: `ApiProblem.CodeFor` yields `validation_failed|unauthorized|forbidden|not_found|conflict|rate_limited|server_error`. Verify these against the contract's code list. `invalid_credentials` for login is handled by `InvalidCredentialsException`, not read.
- m14. `AddMemoryCache` (Infrastructure `DependencyInjection.cs:29`) is used only by `DefaultProjectProvider`, as documented (Backend-Architecture.md:35). In-process caching only, so it is not a caching server. OK. The `PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning` suppression (`:27`) is justified by a DB trigger and check constraint.

## Raw SQL and packages (item 4)
- Raw SQL appears only in `Infrastructure/Persistence/Repositories/SummaryReader.cs:16-24`. It uses `Database.SqlQuery<T>` with an interpolated `FormattableString`, so `currentUserId` is a SQL parameter. It states `t.IsDeleted = 0 AND p.IsDeleted = 0`. Compliant. Only one `SqlQuery`, `FromSql` or `ExecuteSql` call exists in `src/backend`.
- No Dapper, MediatR, AutoMapper or FluentValidation: they appear in no `csproj`.
- NuGet package references found (versions are in `Directory.Packages.props`, which I did not read, so I could not tell what was added since b3f0673). All are on the §11 allow-list:
  - Api: `JwtBearer`, `AspNetCore.OpenApi`, `Swashbuckle.AspNetCore.SwaggerUI`, `EntityFrameworkCore.Design`.
  - Infrastructure: `EntityFrameworkCore.SqlServer`, `Microsoft.Extensions.Identity.Core` (allowed, password hasher only; used in `Infrastructure/Security/PasswordHasher.cs`).
  - Tests: `Mvc.Testing`, `Test.Sdk`, `xunit`, `xunit.runner.visualstudio`.
  - Allow-listed items I could not confirm were new: `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.Extensions.Identity.Core`, `Microsoft.AspNetCore.Authentication.JwtBearer` (confirm they were already referenced at b3f0673 or just added).
- Frontend `package.json` extras versus §11 allow-list:
  - `prettier` (and the `format` scripts) is not on the allow-list; it needs user approval or removal.
  - `@testing-library/dom` is a peer dependency of `@testing-library/react`, so it is acceptable, but record it.
  - `@types/jest` is covered by `@types/*`.
  - `jest-environment-jsdom`, `@testing-library/jest-dom` and `user-event` are allowed.
  - `@playwright/test` is not yet present, which is fine.
  - Not on the list: any UI kit, state library or router. None is present.

## Frontend (item 5)
- No `any` and no `@ts-ignore` in `app|components|features|services|hooks|utils|types` (grep).
- `fetch(` appears only in `services/apiClient.ts:53` and the BFF server helper `app/bff/_lib/bff.ts:73`. The BFF one is server-side and allowed (it is the proxy, not browser code).
- No `/projects`, `projectId`, `react-router` or `vite` anywhere in `src/` outside the backend domain and persistence, where the project id is internal. No `projectId` or `passwordHash` field in the frontend.
- Permission logic is not duplicated: `canEdit/canDelete` come from the API (`TaskDetailView.tsx:77,82,105`, `TaskEditView.tsx:47`). Only `AuthenticatedShell.tsx:26` and `AddUserForm.tsx:26` check `role === "Admin"`, and both are cosmetic (nav item and an "Administrators only" page). The API enforces `AdminOnly` anyway. Acceptable.
- Cross-feature imports (violates `.claude/rules/react-typescript.md`: features must not import each other's internals):
  - `features/dashboard/components/DashboardView.tsx:11` imports `@/features/tasks/components/TaskTable`.
  - `features/tasks/components/TaskCreateView.tsx:7` and `features/users/components/AddUserForm.tsx:7` import `@/features/auth/hooks/useCurrentUser`.
  - Fix: move `TaskTable` to `components/` if it is generic enough (it is presumably task-specific, so rather expose it through a public `features/tasks` entry). `useCurrentUser` and `CurrentUserProvider` are cross-cutting auth context. Treat them as the allowed shared auth surface, and document that exception in Frontend-Architecture, or move the hook to `hooks/`. I did not read `TaskTable` to judge its genericness.
- Server components by default: route pages are thin and compose feature views. The feature views are `"use client"` (for example `DashboardView.tsx:1`), as the architecture prescribes for client-side data fetching. The `app/(app)/layout.tsx` content was not checked for needless `"use client"`.
- `proxy.ts` is correct for Next 16 (`src/frontend/proxy.ts`). The matcher excludes `bff/`. It is an optimistic gate only.
- Stray generated file: `src/frontend/AGENTS.md` is written by `next dev` (its own header says so). It is not in the structure in `CLAUDE.md` §6 and it duplicates agent instructions in a second place. Recommendation: do not commit it. Either delete it (needs approval) or add `src/frontend/AGENTS.md` to `.gitignore`, noting Next re-creates it. I saw no `CLAUDE.md` inside `src/frontend` in the glob.
- `tsconfig.tsbuildinfo` and `next-env.d.ts` exist but are ignored by `.gitignore:30-31`.
- The deleted `.gitkeep` files (`features/auth|dashboard|tasks`, `hooks`, `utils`) are fine: those directories now contain real files. `features/users` also has files. This is a normal and desired deletion, but commit it together with the code.

## Commit and ignore (item 6)
- Commit as separate logical commits (only when the user asks): (1) backend Application/Api/Infrastructure repositories, (2) integration tests, (3) frontend, (4) docs. The uncommitted Acceptance-Criteria.md edit belongs with the tests.
- Do not commit: `src/backend/TaskManagement.Api/.local/` (ignored), `.claude/settings.local.json` (ignored), `src/frontend/AGENTS.md` (proposed ignore), build output (`bin/`, `obj/`, `.next/`, `node_modules/` are ignored).
- Add to `.gitignore` if you adopt the AGENTS.md recommendation. `.local/` (line 37) is a global pattern, which is good enough for the credentials file.
- Verify with `git status --ignored` that no `bin/obj` content is tracked. I saw `obj/` and `bin/` content on disk, and `.gitignore` covers it.

## Required follow-ups for the coordinator
1. Backend-developer: fix M1 (forwarded headers + BFF forwarding in the frontend; coordinate with frontend-developer, since the BFF files are owned by the frontend).
2. User decision on M2 (keep `JwtTokenService` in Api and document it, or approve a package and move it). I can update the architecture doc once decided.
3. User approval or removal of `prettier`.
4. Frontend: resolve the cross-feature imports and stop `AGENTS.md` from being committed.
5. Contract questions: Location headers (m10), error code list (m13), response DTO parity (m12). These need a follow-up pass.
