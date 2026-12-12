# Development Environment — Readiness Report

Date: 2026-12-12 · Method: read-only inspection (no installs, upgrades, system changes, or database changes). Details: [Tool-Versions.md](Tool-Versions.md), [Dependencies.md](Dependencies.md), [Setup-Instructions.md](Setup-Instructions.md).

## 0. Update (after SQL Server reinstall)

- A new instance **`.\SQLEXPRESS2022`** (SQL Server 2022 Express 16.0.1000.6) now exists and is the project instance. The signed-in Windows login is **sysadmin and dbcreator** there (verified: `IS_SRVROLEMEMBER` = 1, create-database permission = 1); it contains only system databases.
- **B1 resolved:** .NET SDK 10.0.405 + ASP.NET Core 10.0.16 installed. **B2 resolved:** `dotnet-ef` 10.0.16 local tool (`dotnet-tools.json`).
- **B3 resolved** via the new instance (the old `.\SQLEXPRESS` instance is untouched and unused by this project).
- **Status: READY for scaffolding.** No database has been created yet.

## 1. Verdict (original, before updates): **NOT READY to scaffold — 3 blockers, all small**

| # | Blocker | Fix | Needs approval |
|---|---------|-----|----------------|
| B1 | **.NET 10 SDK not installed** (only SDK 9.0.302; ASP.NET Core 10 runtime also missing) | `winget install Microsoft.DotNet.SDK.10` (side-by-side) | ✋ you |
| B2 | **`dotnet-ef` not installed** | local tool `dotnet-ef 10.0.16` after B1 | ✋ you |
| B3 | **No permission to create databases** on `.\SQLEXPRESS` (not `dbcreator`/`sysadmin`) | sysadmin grants `dbcreator` (or use LocalDB / admin-created DB) | ✋✋ you + a SQL admin |

Everything else is ready: Git 2.37.0, Node 26.14.0, npm 11.21.3, SQL Server 2022 Express running with Windows authentication working, SSMS 20, VS Code 1.150.0, winget.

## 2. Corrections to earlier assumptions
| Earlier assumption | Reality | Action |
|--------------------|---------|--------|
| .NET SDK available (user) | 9.0.302 only | B1 |
| EF Core CLI available (user) | not found | B2 |
| SQL Server on default instance | named instance `.\SQLEXPRESS` | connection string updated in setup docs; no design change |
| Visual Studio can be used for .NET 10 | VS 2022 17.14 cannot target .NET 10 | develop with CLI + VS Code (or VS 2026 later) |
| Prettier not needed | formatter requested | proposed as dev dependency (E2) |
| TypeScript/ESLint "latest" | TS 7.0.2 and ESLint 10 are incompatible with `eslint-config-next` | pin TS 5.9.3, ESLint 9.39.5 |

## 3. Recommended Stack (pinned)
Backend `net10.0`, EF Core **10.0.16** (not 11.x), JwtBearer 10.0.16, Identity.Core 10.0.16, OpenApi 10.0.16, Swashbuckle.SwaggerUI 10.3.1; tests xunit 2.9.3 + Mvc.Testing 10.0.16.
Frontend Next.js **16.5.1**, React **19.3.1**, TypeScript **5.9.3**, ESLint **9.39.5**, Prettier **3.10.2**, `fetch` (no Axios); tests Jest 30.5.2 (2 components) and Playwright 1.66.0.
No Vite, no React Router.

## 4. Environment Configuration Plan
| File | Committed | Contents |
|------|-----------|----------|
| `src/backend/TaskManagement.Api/appsettings.json` | yes | non-secret defaults (Jwt issuer/audience/lifetime, DefaultProject config, logging) |
| `appsettings.Development.json` | yes | connection string `Server=.\SQLEXPRESS2022;Database=TaskManagement_Dev;Integrated Security=true;TrustServerCertificate=true;` — no secrets (Windows auth) |
| User secrets (`dotnet user-secrets`) | **never** (stored in your profile) | `Jwt:SigningKey`, `Bootstrap:*`, `Seed:DemoUserPassword` |
| Environment variables (non-dev) | never | same keys, `__` separators |
| `src/frontend/.env.example` | yes | `BACKEND_BASE_URL`, `SESSION_COOKIE_NAME` placeholders |
| `src/frontend/.env.local` | **never** (git-ignored; created by you) | local values; no secrets; no `NEXT_PUBLIC_*` secrets, ever |

`.gitignore` already excludes `.env*` (except `.env.example`), `secrets.json`, keys, `bin/obj/node_modules/.next`.

## 5. Database Plan (nothing created yet)
- Instance `.\SQLEXPRESS2022`, dev DB `TaskManagement_Dev`, test DBs `TaskManagement_Test_<guid>` (created/dropped by integration tests). Existing databases (BluePrism_Dev, ScapeIQ, ScapeIQMVP, sparkCheck, SparkCheck_Dev) are never touched.
- Sequence once B1–B3 are done and you approve: `--migrate` (apply reviewed migration) → `--seed` (creates the single default project from `DefaultProject:*` config; demo data in Development) → `/health` confirms exactly one default project.
- I will **not** create or drop any database without your explicit approval.

## 6. Toolkit (minimal)
Validation: HTML constraints + small helpers (frontend), DataAnnotations + service validation (backend). Logging: built-in `ILogger` JSON console. API docs: OpenAPI + Swagger UI. Formatting: `dotnet format`/`.editorconfig`, Prettier, `eslint --fix`. Testing: xunit, Mvc.Testing, Jest + RTL, Playwright.

## 7. Risks
| Risk | Mitigation |
|------|-----------|
| Node 26 is very new; a dependency might lag | Next.js/Jest/Playwright engines allow it; fallback = side-by-side Node LTS (with approval) |
| Windows auth + Express: CI/other hosts differ | connection string override via environment variable |
| Express edition limits (10 GB DB, 1 GB RAM buffer pool) | ample for development/tests |
| Package versions drift between this report and install day | re-verify with `npm view` / `dotnet package search` at install |
| VS 2022 users opening the .NET 10 solution | documented; use VS Code/CLI |
| Uncommitted docs | `docs/environment/` is new and uncommitted (the Claude Code configuration is already committed as `5f92ccf`) |

## 8. Approvals Requested
| # | Approve? |
|---|----------|
| E0 | Install .NET 10 SDK via winget (B1) |
| E0b | `dotnet-ef` 10.0.16 as local tool (B2) |
| E0c | Database permission route for B3: **A** grant `dbcreator` (recommended) / **B** admin-created dev DB / **C** LocalDB |
| E1–E5 | Dependency decisions in [Dependencies.md §5](Dependencies.md) |
| — | Then: commit `docs/environment/`, and proceed to project creation (scaffolding) |
