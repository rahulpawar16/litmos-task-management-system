# Task Management System

Authenticated users create, assign and track tasks. Every task belongs to one seeded **default project** whose `ProjectType` (Billable / NonBillable) classifies it. There is no project-management module.

Features: register/login, task CRUD with status/priority, filter/sort/paging, soft delete, dashboard summary, and an Admin-only add-user form.

| Part | Technology |
|------|-----------|
| Frontend (`src/frontend`) | Next.js 16 (App Router), React 19, TypeScript, CSS Modules |
| Backend (`src/backend`) | ASP.NET Core Web API, C#, .NET 10, EF Core 10 |
| Database | SQL Server (Windows authentication) |
| Tests | xUnit, `WebApplicationFactory`, Jest (2 components); Playwright E2E not yet implemented |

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

## 1. Setup (one time)

Run from the repository root in PowerShell.

1. **Install prerequisites** (see above) and make sure SQL Server is running and your Windows login has the `dbcreator` role.
2. **Restore tools and packages**

   ```powershell
   dotnet tool restore
   dotnet restore TaskManagement.sln
   cd src/frontend; npm install; cd ../..
   ```

3. **Configure the backend.** Nothing to do for the JWT key or connection string: `appsettings.Development.json` already has a local-only signing key and the connection string (`.\SQLEXPRESS2022`, database `TaskManagement_Dev`); edit that file if your SQL Server instance differs. Only set the demo password:

   ```powershell
   dotnet user-secrets set "Seed:DemoUserPassword" "<demo password, 8+ chars with upper, lower, digit>" --project src/backend/TaskManagement.Api
   ```

4. **Create the database and load data** (creates `TaskManagement_Dev`, applies migrations, seeds the default project, demo users and sample tasks):

   ```powershell
   dotnet run --project src/backend/TaskManagement.Api -- --migrate
   dotnet run --project src/backend/TaskManagement.Api -- --seed --demo
   ```

5. **Configure the frontend**

   ```powershell
   Copy-Item src/frontend/.env.example src/frontend/.env.local   # values are non-secret
   ```

## 2. Run the application

Use two terminals.

```powershell
# Terminal 1: API  ->  http://localhost:5080  (health: /health, Swagger: /swagger)
dotnet run --project src/backend/TaskManagement.Api --launch-profile http
```

```powershell
# Terminal 2: web app  ->  http://localhost:3000
cd src/frontend
npm run dev
```

Open <http://localhost:3000> and sign in with one of the demo users below. 

## 3. Stop the application

- Press `Ctrl+C` in each terminal (API and web app) and wait for the process to exit.
- If a process was left running in the background or a port is still busy (`5080` API, `3000` web), find and stop it:

  ```powershell
  Get-NetTCPConnection -LocalPort 5080,3000 -State Listen -ErrorAction SilentlyContinue | Select-Object LocalPort, OwningProcess
  Stop-Process -Id <OwningProcess>
  ```

- Stopping the apps does not touch the database; your data is kept in `TaskManagement_Dev` for the next run.

## 4. Demo users

`--seed --demo` (Development only) creates these accounts on the reserved `.test` domain. Both use the password you set in `Seed:DemoUserPassword` in step 3 above, so you choose it and no password is stored in the repository.

| Role | Email | Password |
|------|-------|----------|
| Admin | `admin@taskmanagement.test` | the `Seed:DemoUserPassword` value you set |
| User | `alice@taskmanagement.test` | the `Seed:DemoUserPassword` value you set |

- Admin can also open `/users/create` to add more users and can edit/delete any task. A regular User can edit tasks they created or are assigned, and delete tasks they created.
- A third demo user (`bob@taskmanagement.test`, role User) is seeded too, which is handy for testing assignment.
- If you skip `Seed:DemoUserPassword`, random passwords are generated and written to `src/backend/TaskManagement.Api/.local/dev-seed-credentials.txt` (git-ignored). Users that already exist are not changed; to reset a password, drop `TaskManagement_Dev` and repeat step 4.
- For demo/local use only. Never reuse these accounts or passwords outside development.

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
| JWT signing key | Development: local-only key in `appsettings.Development.json`. Any other environment: **secret** via `Jwt__SigningKey` (the API refuses to start without a 32+ char key) |
| CORS | `Cors:AllowedOrigins` (empty = disabled; the browser talks only to Next.js) |
| Logging | `Logging` section; JSON console output |
| Frontend | `src/frontend/.env.local` from `.env.example` (`BACKEND_BASE_URL`, `SESSION_COOKIE_NAME`; never `NEXT_PUBLIC_` secrets) |

## API documentation

Contract of record: [`docs/architecture/API-Contracts.md`](docs/architecture/API-Contracts.md). In Development, Swagger UI is at <http://localhost:5080/swagger> (OpenAPI document: `/openapi/v1.json`). All endpoints except register, login and `/health` require `Authorization: Bearer <jwt>`.

| Method and route | Purpose | Access |
|---|---|---|
| `POST /api/auth/register`, `POST /api/auth/login` | Register (role is always `User`); log in | Anonymous (rate-limited) |
| `GET /api/auth/me` | Current user | Signed in |
| `GET /api/users/lookup` | Active users for the assignee picker | Signed in |
| `POST /api/users` | Add a user | Admin |
| `GET /api/tasks` | List: `status`, `priority`, `assignedToUserId`, `assignedToMe`, `projectType`, `sortBy`, `sortDirection`, `page`, `pageSize` (max 100) | Signed in |
| `GET /api/tasks/summary` | Counts by status, priority, project type, assigned to me | Signed in |
| `GET/POST /api/tasks`, `GET/PUT/DELETE /api/tasks/{id}`, `PATCH /api/tasks/{id}/status` | Task CRUD and status (edit: creator, assignee or Admin; delete: creator or Admin) | Signed in |

Errors are ProblemDetails with `code`, `errors` and `traceId`. The browser never calls the API directly; it goes through the Next.js `/bff/*` proxy.

## Database instructions

- Database `TaskManagement_Dev` on `.\SQLEXPRESS2022`, Windows authentication. Schema comes only from EF Core migrations; see [`docs/database/`](docs/database/Database-Implementation.md).
- Apply migrations: `dotnet run --project src/backend/TaskManagement.Api -- --migrate`. Seed: `-- --seed --demo` (safe to re-run; no duplicates).
- Review a migration as SQL before applying: `dotnet ef migrations script --project src/backend/TaskManagement.Infrastructure --startup-project src/backend/TaskManagement.Api`.
- Check the model matches migrations: `dotnet ef migrations has-pending-model-changes --project src/backend/TaskManagement.Infrastructure --startup-project src/backend/TaskManagement.Api`.
- Reset the dev data: drop `TaskManagement_Dev`, then run `--migrate` and `--seed --demo` again.
- Integration tests create and drop their own `TaskManagement_Test_<guid>` databases and never touch the dev database.

## Troubleshooting

| Symptom | Cause and fix |
|---|---|
| `--migrate` fails with "CREATE DATABASE permission denied" | Your Windows login needs the `dbcreator` role (see `docs/environment/Setup-Instructions.md` step 3). |
| Cannot connect to SQL Server | Check the instance name and that the service is running; edit the connection string in `appsettings.Development.json`. |
| API will not start: signing key error | Outside Development set `Jwt__SigningKey` (32+ characters). In Development it comes from `appsettings.Development.json`. |
| Port 5080 or 3000 already in use | Stop the old process (see "Stop the application"). |
| Login page shows a network or 502 error | The API is not running, or `BACKEND_BASE_URL` in `src/frontend/.env.local` is wrong (default `http://localhost:5080`). |
| Every page redirects to `/login` | The session cookie expired (60 min, no refresh) or `SESSION_COOKIE_NAME` differs from `.env.example`. Sign in again. |
| `429 rate_limited` on login | Too many attempts in the window; wait for the `Retry-After` seconds. |
| Cannot sign in as a demo user | Passwords are set at first seed only. Check `src/backend/TaskManagement.Api/.local/dev-seed-credentials.txt`, or reset the dev DB (above). |
| `npm run format:check` fails | Known: `styles/globals.css` is not Prettier-formatted. Run `npx prettier --write styles/globals.css`. |

## Final validation and handover

Last full run (2026-12-12): build 0 warnings/errors; 121 unit + 142 integration + 8 Jest tests passing; lint, typecheck and `npm run build` clean. Acceptance status, known gaps and the Git checklist: [`docs/Handover.md`](docs/Handover.md); evidence: `docs/requirements/Acceptance-Criteria.md`.

## Git

Work on feature branches, commit only when asked, never push without approval. See `.claude/rules/git-workflow.md`.
