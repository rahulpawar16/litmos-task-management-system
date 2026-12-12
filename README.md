# Task Management System

Authenticated users create, assign and track tasks. Every task belongs to one seeded **default project** whose `ProjectType` (Billable / NonBillable) classifies it. There is no project-management module.

Status: **scaffold only** (structure, build, health check). Business features are built phase by phase after approval.

| Part | Technology |
|------|-----------|
| Frontend (`src/frontend`) | Next.js 16 (App Router), React 19, TypeScript, CSS Modules |
| Backend (`src/backend`) | ASP.NET Core Web API, C#, .NET 10, EF Core 10 |
| Database | SQL Server (Windows authentication) |
| Tests | xUnit, `WebApplicationFactory`, Jest (2 components), Playwright (later) |

Requirements, architecture and decisions live in [`docs/`](docs) (start with `docs/requirements/PRD.md` and `docs/architecture/System-Architecture.md`). Project rules for Claude Code: [`CLAUDE.md`](CLAUDE.md).

## Repository layout

```
src/frontend/                     Next.js app (own package.json)
src/backend/
  TaskManagement.Api/             controllers, middleware, auth wiring, composition root
  TaskManagement.Application/     services, DTOs, abstractions, app exceptions
  TaskManagement.Domain/          entities, enums, domain rules
  TaskManagement.Infrastructure/  EF Core, repositories, JWT/password, seeders
tests/
  TaskManagement.UnitTests/       Domain + Application, hand-written fakes
  TaskManagement.IntegrationTests/ WebApplicationFactory against the API
docs/                             requirements, architecture, database, environment
.claude/                          rules, agents, skills, hooks, settings
TaskManagement.sln  global.json  Directory.Build.props  Directory.Packages.props  dotnet-tools.json
```

Project references: `Api → Application, Infrastructure`; `Infrastructure → Application, Domain`; `Application → Domain`; `Domain → (none)`.

## Prerequisites

.NET SDK **10.0.x** (pinned by `global.json`), Node.js ≥ 20.9 (developed on 26.x), npm, SQL Server (this machine: `.\SQLEXPRESS2022`, Windows authentication, login needs the `dbcreator` role). See [`docs/environment/`](docs/environment/Setup-Instructions.md).

## Run locally

Backend (from the repository root):

```powershell
dotnet tool restore                                    # installs dotnet-ef 10.0.16 (local tool)
dotnet user-secrets set "Jwt:SigningKey" "<random 48+ chars>" --project src/backend/TaskManagement.Api
dotnet run --project src/backend/TaskManagement.Api --launch-profile http
```

- API: `http://localhost:5080` · health: `http://localhost:5080/health` · Swagger UI (Development): `http://localhost:5080/swagger`
- The API refuses to start without `Jwt:SigningKey` (≥ 32 chars) and `ConnectionStrings:Default` (set for Development in `appsettings.Development.json`). Secrets belong in user-secrets or environment variables, never in files.
- No database exists yet; the first migration and the default-project seed are separate, approved steps.

Frontend:

```powershell
cd src/frontend
Copy-Item .env.example .env.local        # values are non-secret; edit if your API URL differs
npm install
npm run dev                               # http://localhost:3000
```

## Verify

```powershell
dotnet build TaskManagement.sln
dotnet test TaskManagement.sln
cd src/frontend; npm run lint; npm run typecheck; npm run format:check; npm test; npm run build
```

## Configuration

| Item | Where |
|------|-------|
| Connection string | `appsettings.Development.json` (Windows auth, no password); other environments: `ConnectionStrings__Default` |
| JWT issuer / audience / lifetime | `appsettings.json` → `Jwt` |
| JWT signing key | **secret**: `dotnet user-secrets` or `Jwt__SigningKey` |
| CORS | `Cors:AllowedOrigins` (empty = disabled; the browser talks only to Next.js) |
| Logging | `Logging` section; JSON console output |
| Frontend | `src/frontend/.env.local` from `.env.example` (`BACKEND_BASE_URL`, `SESSION_COOKIE_NAME`; never `NEXT_PUBLIC_` secrets) |

## Git

Work on feature branches, commit only when asked, never push without approval. See `.claude/rules/git-workflow.md`.
