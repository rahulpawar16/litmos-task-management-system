---
paths:
  - "src/backend/**"
  - "tests/TaskManagement.*/**"
---

# ASP.NET Core / C# rules

Reference: `docs/architecture/Backend-Architecture.md`.

## Layer boundaries
- `Api → Application → Domain`; `Infrastructure → Application, Domain`. Api references Infrastructure only in composition (`Program.cs` / `AddInfrastructure`).
- **Domain**: entities, enums, invariants; no EF Core, ASP.NET, JSON or logging dependencies.
- **Application**: services, DTO records, `TaskPermissions`, abstractions (`ITaskRepository`, `IUserRepository`, `IProjectRepository`, `ISummaryReader`, `IUnitOfWork`, `IPasswordHasher`, `ITokenService`, `ICurrentUser`). No EF types.
- **Infrastructure**: EF Core, repositories, raw-SQL summary reader, JWT/password implementations, seeders.
- **Api**: thin controllers — bind → call one service method → return DTO/status. No business logic, no `DbContext`.
- Mapping by hand (extension methods). No AutoMapper, MediatR, CQRS, FluentValidation (not approved).

## Standards
- .NET 10, `<Nullable>enable</Nullable>`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`. Async end-to-end with `CancellationToken`; no `.Result`/`.Wait()`; no `async void`.
- Constructor injection; services scoped; options classes validated with `ValidateOnStart`.
- Time via `TimeProvider`; never `DateTime.Now`. All stored times UTC.
- Validation: DataAnnotations for request shape; business validation in services throws `ValidationException` (field → messages). Enums validated (string names only; integers rejected).
- Errors: throw `NotFoundException`, `ForbiddenException`, `ConflictException`, `ValidationException`; the global `IExceptionHandler` maps to ProblemDetails. No try/catch in controllers.
- Creator = `ICurrentUser.Id`; `ProjectId` = `DefaultProjectService`. Never accept `projectId`, `createdByUserId`, or `role` from clients.
- Logging: `ILogger<T>` with message templates (`"Task {TaskId} deleted by {UserId}"`), never string interpolation; never log passwords, tokens, hashes, request bodies of auth endpoints.
- No new NuGet packages beyond the allow-list in `docs/architecture/System-Architecture.md` §11 without user approval. No Dapper, no MongoDB.
- No Project Management endpoints or services.
- Public API surface changes must match `docs/architecture/API-Contracts.md`; update the contract first (with approval), then code.
- Build before reporting done: `dotnet build TaskManagement.sln`; run relevant `dotnet test --filter` and report real output.
