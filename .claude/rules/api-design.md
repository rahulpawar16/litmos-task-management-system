---
paths:
  - "src/backend/TaskManagement.Api/**"
  - "src/backend/TaskManagement.Application/**"
  - "src/frontend/services/**"
  - "src/frontend/types/**"
  - "docs/architecture/API-Contracts.md"
---

# API design rules

Contract of record: `docs/architecture/API-Contracts.md`. **Do not add, rename or change an endpoint, field or status code without updating the contract first and getting approval.**

- Base `/api`, JSON `camelCase`, enums as **strings** (integers rejected), dates ISO-8601 UTC.
- Only these endpoints exist: `POST auth/register|login`, `GET auth/me`, `POST users`, `GET users/lookup`, `GET|POST tasks`, `GET|PUT|DELETE tasks/{id:int}`, `PATCH tasks/{id}/status`, `GET tasks/summary`, `GET /health`. **No `/api/projects`, no user list/edit/delete.**
- Route constraint `{id:int}` so `summary` is never captured as an id.
- Status codes: 200, 201 (+`Location`), 204, 400, 401, 403, 404, 409, 429, 500. Missing/soft-deleted → 404; not permitted → 403; unauthenticated → 401.
- Errors: RFC 7807 ProblemDetails + `code`, `errors` (400 only), `traceId`. Generic login failure (`invalid_credentials`) for wrong password, unknown email, inactive user.
- Request DTOs contain only client-settable fields: no `projectId`, `createdByUserId`, `role`, `isDeleted`. Unknown properties are ignored, never bound.
- Responses never expose `PasswordHash`, `projectId`, `isDeleted`. Task responses include `projectType`, `assignedTo`, `createdBy`, `permissions{canEdit,canDelete}`.
- List: filters combine with AND; invalid filter/sort/paging → 400 (no silent ignoring); `pageSize` 1–100 default 20; sort whitelist `createdDate|title|priority`, tie-break `Id`.
- Controllers: attribute routing, `[ApiController]`, `[Authorize]` by default, `[AllowAnonymous]` explicitly on register/login only; `ProducesResponseType` for every status returned (feeds OpenAPI).
- Frontend mirror: `types/api.ts` must match the contract; service functions are thin typed wrappers over `apiClient`; the browser calls `/bff/api/...`.
