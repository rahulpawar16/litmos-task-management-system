---
name: aspnet-api-endpoint
description: Implement or change an ASP.NET Core Web API endpoint end to end across Api, Application and Domain (controller action, request/response DTOs, service method, validation, authorization, ProblemDetails) matching docs/architecture/API-Contracts.md. Use for any task, auth or user endpoint.
---

# ASP.NET Core API endpoint

Inputs: the endpoint row in `docs/architecture/API-Contracts.md`, AC ids. **If the contract needs changing, stop and ask for approval first.**

## Steps
1. **Contract check:** route, verb, DTO fields/rules, status codes, auth requirement. Never add project endpoints or user-management endpoints.
2. **Domain:** add/adjust entity behaviour (`TaskItem.Update`, `ChangeStatus`, `SoftDelete`) so invariants live in Domain. No EF/ASP.NET dependencies.
3. **Application:** request/response `record` DTOs with DataAnnotations; service method (`TaskService.XxxAsync`) doing business validation (assignee exists + active, enum range), permission check via `TaskPermissions`, default project via `DefaultProjectService`, creator via `ICurrentUser`; throw `NotFound/Forbidden/Conflict/ValidationException`. Add repository interface members if needed (implementation is `database-specialist`'s).
4. **Api:** thin controller action: `[HttpX("...")]`, `[Authorize]`/policy, `[ProducesResponseType]` for each status, `CancellationToken`, return `CreatedAtAction` / `NoContent` / `Ok`. No logic, no `DbContext`.
5. **Logging:** `ILogger` message templates with ids only; no secrets.
6. **Unit-testable:** services depend on interfaces only; leave tests to qa-engineer or list the cases needed (401/403/404/400, over-posting, soft-deleted).
7. **Verify:** `dotnet build TaskManagement.sln`; run targeted `dotnet test --filter` if tests exist. Report real output.

## Checklist
- DTO has no `projectId`/`createdByUserId`/`role`/`isDeleted`; responses omit `PasswordHash`
- `{id:int}` constraint; `summary` route unaffected
- Errors flow through the global handler; no try/catch in controllers
