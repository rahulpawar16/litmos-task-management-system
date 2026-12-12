# Backend Architecture

## 1. Layering and Dependency Rule

```
Api ──▶ Application ──▶ Domain
 │           ▲
 └──▶ Infrastructure ──┘   (Infrastructure → Application, Domain)
```

Api references Infrastructure **only** in `Program.cs`/DI extension to compose the app. No controller or service references EF Core types.

## 2. Layer Responsibilities

### TaskManagement.Domain — "what the business is"
- Entities: `User`, `Project`, `TaskItem` (named `TaskItem` to avoid clashing with `System.Threading.Tasks.Task`; table `Tasks`).
- Enums: `UserRole {User, Admin}`, `TaskItemStatus {Backlog, ToDo, InProgress, Done}`, `TaskPriority {Low, Medium, High, Critical}`, `ProjectType {Billable, NonBillable}`.
- Behaviour with invariants (private setters, factory/methods): `TaskItem.Create(...)`, `Update(...)`, `ChangeStatus(...)`, `SoftDelete(now)`; `Project.MarkDeleted()` throws if `IsDefault`; `User.Create(...)` forces `Role=User` unless called by seeder factory `CreateAdmin`.
- Domain exceptions only (`DomainRuleException`). No EF, no ASP.NET, no JSON attributes.

### TaskManagement.Application — "what the system does"
- Use-case services (plain classes, scoped DI): `AuthService`, `UserService`, `TaskService`, `SummaryService`, `DefaultProjectService`.
- DTOs (records) for requests/responses; mapping by hand (extension methods) — no AutoMapper.
- Validation: DataAnnotations on request DTOs for shape; services enforce business validation (assignee exists + active, enum range, permissions) and throw `ValidationException` (field → messages).
- Authorization rules as pure code: `TaskPermissions.CanEdit(task, caller)`, `CanDelete(task, caller)`.
- Abstractions implemented elsewhere: `ITaskRepository`, `IUserRepository`, `IProjectRepository`, `ISummaryReader`, `IUnitOfWork`, `IPasswordHasher`, `ITokenService`, `ICurrentUser` (id, role), `TimeProvider` (built-in).
- App exceptions: `NotFoundException`, `ForbiddenException`, `ConflictException`, `ValidationException`.

### TaskManagement.Infrastructure — "how it talks to the outside"
- `AppDbContext`, `IEntityTypeConfiguration<T>` classes (all constraints, indexes, enum conversions), `Migrations/`.
- Repository implementations; LINQ filtering/sorting/paging in `TaskRepository` (`AsNoTracking`, projection to read models).
- `SummaryReader` — **parameterized raw SQL** (`Database.SqlQuery<SummaryRow>`), not LINQ.
- `PasswordHasher` adapter (wraps `Microsoft.AspNetCore.Identity.PasswordHasher<User>`), `JwtTokenService`.
- Seeders: `ReferenceDataSeeder` (default project; Bootstrap admin) and `DemoDataSeeder` (Development only).
- `DefaultProjectProvider` (reads `IsDefault = 1 AND IsDeleted = 0`, caches the resolved id in `IMemoryCache` for 5 min; never hard-coded).

### TaskManagement.Api — "HTTP surface"
- Controllers (`AuthController`, `UsersController`, `TasksController`) — bind, call one service method, return DTO/status code.
- Middleware/handlers: `IExceptionHandler` (global ProblemDetails), JWT bearer + `OnTokenValidated` active-user check, rate limiter for auth endpoints, request logging with correlation id.
- `CurrentUser : ICurrentUser` from `HttpContext.User`.
- Swagger/OpenAPI, health checks, `Program.cs` (also handles CLI args `--migrate`, `--seed`, see §7).

## 3. Folder Layout

```
TaskManagement.Domain/        Entities/ Enums/ Exceptions/
TaskManagement.Application/   Abstractions/ Auth/ Users/ Tasks/ Summary/ Projects/ Common/(exceptions, paging)
TaskManagement.Infrastructure/Persistence/(AppDbContext, Configurations/, Migrations/, Repositories/, Seeding/)
                              Security/(PasswordHasher, JwtTokenService)  DependencyInjection.cs
TaskManagement.Api/           Controllers/ Middleware/ Contracts/(none; DTOs live in Application) Program.cs appsettings*.json
```

Features are grouped by folder inside Application (Auth, Users, Tasks, Summary) so a feature's service, DTOs and interfaces sit together — modular without extra projects.

## 4. Request Pipeline

`ExceptionHandler → HTTPS redirect → Routing → RateLimiter → Authentication → Authorization → Controllers`.

Auth endpoints: `[AllowAnonymous]` + rate-limit policy `auth` (fixed window, 10/min/IP). Everything else `[Authorize]`; `POST /api/users` uses policy `AdminOnly` (`RequireRole("Admin")`).

## 5. Error Handling Map

| Exception | HTTP | ProblemDetails `code` |
|-----------|------|----------------------|
| model-binding / DataAnnotations failure (incl. bad enum) | 400 | `validation_failed` |
| `ValidationException` | 400 | `validation_failed` |
| `ConflictException` (duplicate email) | 409 | `conflict` |
| unauthenticated | 401 | `unauthorized` |
| `ForbiddenException` | 403 | `forbidden` |
| `NotFoundException` | 404 | `not_found` |
| `DomainRuleException` | 400/409 (per rule) | `rule_violation` |
| anything else | 500 | `server_error` (details only in Development) |

All carry `traceId`. 5xx logged at Error with exception; 4xx at Information/Warning without sensitive data.

## 6. Key Flows in Code Terms

- **Create task:** `TasksController.Create` → `TaskService.CreateAsync(dto)` → validate → `UserRepository` check assignee active → `DefaultProjectService.GetDefaultProjectIdAsync()` → `TaskItem.Create(projectId, creatorId = ICurrentUser.Id, …, now)` → repository add → unit of work save → map to `TaskResponse`.
- **Edit/Status/Delete:** load tracked entity (query filter hides deleted → 404) → `TaskPermissions` check (403) → domain method → save.
- **Summary:** `SummaryService` → `ISummaryReader.GetAsync(currentUserId)` → single raw SQL round trip.
- **Auth guard for inactive users:** `OnTokenValidated` loads `IsActive` by id; inactive → token rejected (401).

## 7. Startup, Migrations, Seeding

- `dotnet run --project src/backend/TaskManagement.Api -- --migrate` applies migrations then exits.
- `-- --seed` runs `ReferenceDataSeeder` (+ `DemoDataSeeder` when `ASPNETCORE_ENVIRONMENT=Development`) then exits. Both idempotent.
- Normal start never migrates or seeds automatically (prevents surprise schema changes; **migrations require human approval**, G3).
- Startup health check `default-project` verifies exactly one default project; `/health` reports it.

## 8. Logging

Built-in `ILogger` with JSON console formatter (structured, no extra package). Message templates with named properties; scopes carry `TraceId` and `UserId`. Never log passwords, tokens, hashes, or request bodies of auth endpoints.

## 9. Configuration Validation

Options classes (`JwtOptions`, `DefaultProjectOptions`, `BootstrapOptions`) validated at startup (`ValidateOnStart`): missing signing key or <32 bytes fails fast.

## 10. Backend Test Seams

- Unit tests use fakes of the repository/abstraction interfaces and a fixed `TimeProvider`.
- Integration tests use `WebApplicationFactory<Program>` with config overriding the connection string to a unique per-run database, running migrations + reference seeding, signing in via real `/api/auth/login`.
- `public partial class Program` exposed for the factory.
