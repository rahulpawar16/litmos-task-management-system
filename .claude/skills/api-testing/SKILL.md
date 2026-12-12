---
name: api-testing
description: Write and run xUnit integration/API tests with WebApplicationFactory against a throw-away SQL Server database, mapped to acceptance criteria (auth, task CRUD, filters, sorting, paging, soft delete, summary, 401/403/404). Use when verifying any endpoint.
---

# API testing

Reference: `docs/requirements/Acceptance-Criteria.md`, `.claude/rules/testing.md`.

## Steps
1. Pick AC ids to cover; list cases (happy path, validation 400, 401, 403, 404, 409, over-posting, soft-deleted exclusion).
2. Use the shared test fixture: `WebApplicationFactory<Program>`, config override → connection string to `TaskManagement_Test_<guid>` (Windows auth), migrate + reference seed, drop on dispose. **Never the dev database.**
3. Create users via the seeding helper with passwords from test configuration; sign in through `/api/auth/login`; attach `Authorization: Bearer`.
4. Write tests named `Method_Scenario_ExpectedResult`, referencing AC ids; one behaviour per test; deterministic.
5. Required special cases:
   - Task create ignores `projectId`/`createdByUserId`; `ProjectId` equals the default project
   - Inactive/nonexistent assignee → 400
   - `GET /api/tasks/summary` is not captured by `{id}`; counts exclude soft-deleted; hostile-input check for parameterization
   - Priority sort order Low<Medium<High<Critical; invalid filter/sort/page → 400
6. Run the smallest filter first: `dotnet test tests/TaskManagement.IntegrationTests --filter "FullyQualifiedName~<Name>"`; then the full suite when a phase ends.
7. Report: exact command, counts, failures verbatim; add Evidence Log rows only for ACs actually run. Never skip or weaken a failing test; report production defects to the coordinator.

## Manual API probing (optional)
Only against a locally running dev API with approval; never send real secrets in commands.
