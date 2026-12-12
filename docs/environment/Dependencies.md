# Dependencies

Nothing below is installed yet. Each package has a purpose; anything not listed is **not approved** (CLAUDE.md §5). No Vite, React Router, Dapper, MongoDB, Axios, AutoMapper, MediatR, FluentValidation, Serilog, mocking libraries or UI kits.

## 1. Backend (NuGet) — target `net10.0`

| Package | Version | Project | Purpose |
|---------|---------|---------|---------|
| Microsoft.EntityFrameworkCore.SqlServer | 10.0.16 | Infrastructure | EF Core provider for SQL Server (pulls in `Microsoft.EntityFrameworkCore`; relational APIs for `SqlQuery`) |
| Microsoft.EntityFrameworkCore.Design | 10.0.16 (`PrivateAssets=all`) | Api (startup project) | Required by `dotnet ef` migrations |
| Microsoft.AspNetCore.Authentication.JwtBearer | 10.0.16 | Api | JWT bearer validation |
| Microsoft.Extensions.Identity.Core | 10.0.16 | Infrastructure | `PasswordHasher<T>` only (PBKDF2); ADR-014 |
| Microsoft.AspNetCore.OpenApi | 10.0.16 | Api | OpenAPI document generation (ADR-015) |
| Swashbuckle.AspNetCore.SwaggerUI | 10.3.1 | Api | Swagger UI, Development only (ADR-015) |

Built into the framework (no package): ASP.NET Core, DataAnnotations validation, `ILogger` + JSON console formatter, `IExceptionHandler`/ProblemDetails, rate limiter, health checks, `TimeProvider`, `IMemoryCache`, user-secrets.

**Local tool:** `dotnet-ef` 10.0.16 in `dotnet-tools.json` (not global).

## 2. Backend tests

| Package | Version | Project | Purpose |
|---------|---------|---------|---------|
| xunit | 2.9.3 | Unit, Integration | Test framework (see decision E3) |
| xunit.runner.visualstudio | latest stable (4.0.2 listed; verify) | Unit, Integration | Test discovery/run in `dotnet test`, VS Code, VS |
| Microsoft.NET.Test.Sdk | 18.13.0 | Unit, Integration | Test host |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.16 | Integration | `WebApplicationFactory<Program>` |

Fakes are hand-written; no Moq/NSubstitute, no FluentAssertions, no EF in-memory provider.

## 3. Frontend (npm, `src/frontend`)

Runtime
| Package | Version | Purpose |
|---------|---------|---------|
| next | 16.5.1 | App Router, middleware, route handlers (BFF) |
| react, react-dom | 19.3.1 | UI |

Dev
| Package | Version | Purpose |
|---------|---------|---------|
| typescript | 5.9.3 | Strict typing (≠ 7.x, see Tool-Versions N6) |
| @types/node, @types/react, @types/react-dom | latest matching (node 24/26 line, react 19) | Type definitions |
| eslint | 9.39.5 | Linting (project-local) |
| eslint-config-next | 16.5.1 | Next + React + hooks + a11y rules |
| prettier | 3.10.2 | Formatter — **new; not in the earlier allow-list, needs your approval (E2)** |

Frontend tests
| Package | Version | Purpose |
|---------|---------|---------|
| jest, jest-environment-jsdom | 30.5.2 | Component tests (2 components only) |
| @testing-library/react | 16.3.3 | Render/query components |
| @testing-library/jest-dom | latest (verify at install) | DOM matchers |
| @testing-library/user-event | 14.6.15 | User interaction |
| @types/jest | matching Jest 30 | Types |

E2E (`tests/e2e`, own package)
| Package | Version | Purpose |
|---------|---------|---------|
| @playwright/test | 1.66.0 | E2E; browser binaries download (~hundreds of MB) needs approval |

API calls use the built-in `fetch`; **Axios is not installed**.

## 4. Toolkit Recommendations (minimal)

| Need | Recommendation | New dependency? |
|------|----------------|-----------------|
| Frontend validation | Native HTML constraints + small typed helpers in `utils/validation.ts` (required, length, email, password hint); server `fieldErrors` are authoritative. No Zod/Yup/React Hook Form | No |
| Backend validation | DataAnnotations on request records + service-level business validation throwing `ValidationException` → ProblemDetails. No FluentValidation | No |
| Logging | Built-in `ILogger`, JSON console formatter, scopes with `TraceId`/`UserId`. No Serilog | No |
| API documentation | `Microsoft.AspNetCore.OpenApi` + `Swashbuckle.AspNetCore.SwaggerUI` | Yes (2, listed above) |
| Backend testing | xunit + WebApplicationFactory | listed above |
| Frontend testing | Jest + RTL (2 components); Playwright E2E | listed above |
| Formatting | **C#:** `dotnet format` + `.editorconfig` (built into SDK). **TS/CSS/JSON/MD:** Prettier (+ `eslint --fix` hook already in place) | Prettier (1) |

## 5. Decisions Needed (dependencies)

| # | Decision | Recommendation |
|---|----------|----------------|
| E1 | Install all packages listed in §1–§3 at the pinned versions | Approve |
| E2 | Add **Prettier** as a frontend dev dependency (+ hook to run it) | Approve |
| E3 | xunit **2.9.3** (stable, universal tooling) vs xunit.v3 4.0.4 | xunit 2.9.3 |
| E4 | `Swashbuckle.AspNetCore.SwaggerUI` 10.3.1 for the UI | Approve (fallback: OpenAPI doc only) |
| E5 | Playwright browser download | Approve at E2E phase, not now |

## 6. Version Rules
- Every Microsoft.* package equals the 10.0.x patch of the target framework; never mix 11.x with `net10.0`.
- Pin exact versions (no `^`/`*`) in `package.json` and `Directory.Packages.props` (central package management) so builds are reproducible; upgrades are reviewed.
- `package-lock.json` is committed.
