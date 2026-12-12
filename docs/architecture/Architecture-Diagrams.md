# Architecture Diagrams

Mermaid (renders on GitHub / VS Code preview).

## 1. System Context

```mermaid
flowchart LR
  U[User / Admin browser] -->|HTTPS, same origin, HttpOnly cookie| FE[Next.js app\npages + middleware + /bff proxy]
  FE -->|Authorization: Bearer JWT| API[ASP.NET Core Web API]
  API -->|EF Core + raw SQL\nWindows auth| DB[(SQL Server)]
```

## 2. Backend Layers

```mermaid
flowchart TB
  Api[TaskManagement.Api\ncontrollers, middleware, DI root]
  App[TaskManagement.Application\nservices, DTOs, abstractions]
  Dom[TaskManagement.Domain\nentities, enums, rules]
  Inf[TaskManagement.Infrastructure\nEF Core, repos, JWT, hashing, seeders]
  Api --> App
  Api -. composition only .-> Inf
  Inf --> App
  Inf --> Dom
  App --> Dom
```

## 3. Frontend Structure

```mermaid
flowchart LR
  Pages[app/ pages] --> Features[features/auth,users,tasks,dashboard]
  Features --> Comps[components/ shared UI]
  Features --> Svc[services/apiClient + feature services]
  Svc -->|/bff/*| Proxy[app/bff route handlers]
  MW[middleware.ts] -. gates .-> Pages
```

## 4. Workflow Sequences

### W1–W2. Register and Login
```mermaid
sequenceDiagram
  actor U as User
  participant FE as Next.js (/bff)
  participant API as API
  participant DB as SQL Server
  U->>FE: POST /bff/api/auth/register
  FE->>API: POST /api/auth/register
  API->>DB: check email unique, insert (role=User, hash)
  API-->>FE: 201 UserResponse
  FE-->>U: redirect /login
  U->>FE: POST /bff/auth/login
  FE->>API: POST /api/auth/login
  API->>DB: load user, verify hash, IsActive
  API-->>FE: 200 {accessToken, user}
  FE-->>U: Set-Cookie tm_session (HttpOnly) + {user}
```

### W3. Add Additional User (Admin)
```mermaid
sequenceDiagram
  actor A as Admin
  participant FE as Next.js
  participant API as API
  A->>FE: submit /users/create form
  FE->>API: POST /api/users (Bearer, X-CSRF checked at BFF)
  API->>API: policy AdminOnly (else 403)
  API->>API: validate, hash password, force role=User
  API-->>FE: 201 UserResponse (409 if email exists)
  FE-->>A: success message, form cleared
```

### W4–W7. Create Task (default project auto-resolved; self or other assignee)
```mermaid
sequenceDiagram
  actor U as User
  participant FE as Next.js
  participant API as TasksController/TaskService
  participant DP as DefaultProjectService
  participant DB as SQL Server
  U->>FE: click "New task" on /tasks (opens create modal)
  FE->>API: GET /api/users/lookup
  API-->>FE: active users (assignee list, default = self)
  U->>FE: submit {title, description, status, priority, assignedToUserId}
  FE->>API: POST /api/tasks
  API->>DB: assignee exists AND IsActive?
  alt invalid assignee
    API-->>FE: 400 errors.assignedToUserId
  else valid (self or another user)
    API->>DP: GetDefaultProjectId()
    DP->>DB: SELECT Id FROM Projects WHERE IsDefault=1 AND IsDeleted=0 (cached)
    API->>DB: INSERT Task (ProjectId, CreatedByUserId = token user)
    API-->>FE: 201 TaskResponse (projectType shown)
  end
```

### W8–W9. Update Details / Change Status
```mermaid
sequenceDiagram
  participant FE as Next.js
  participant API as TaskService
  participant DB as SQL Server
  FE->>API: PUT /api/tasks/{id} or PATCH /api/tasks/{id}/status
  API->>DB: load task (query filter hides deleted)
  alt not found / deleted
    API-->>FE: 404
  else caller not creator/assignee/Admin
    API-->>FE: 403
  else allowed
    API->>API: validate (assignee active if changed), domain method
    API->>DB: UPDATE (ModifiedDate = now)
    API-->>FE: 200 TaskResponse
  end
```

### W10. Soft-Delete Task
```mermaid
sequenceDiagram
  participant FE as Next.js
  participant API as TaskService
  participant DB as SQL Server
  FE->>FE: confirm dialog
  FE->>API: DELETE /api/tasks/{id}
  API->>DB: load task (live only)
  API->>API: creator or Admin? else 403
  API->>DB: UPDATE IsDeleted=1, ModifiedDate=now
  API-->>FE: 204
  Note over API,DB: Row kept; excluded everywhere afterwards
```

### W11–W12. Dashboard Summary with Billable / NonBillable
```mermaid
sequenceDiagram
  participant FE as Dashboard
  participant API as SummaryService
  participant R as SummaryReader (raw SQL)
  participant DB as SQL Server
  FE->>API: GET /api/tasks/summary
  API->>R: GetAsync(currentUserId)
  R->>DB: parameterized SELECT ... FROM Tasks JOIN Projects WHERE IsDeleted=0
  DB-->>R: one row of counters
  R-->>API: SummaryRow
  API-->>FE: totals, byStatus, byPriority, byProjectType, assignedToMe
```
Classification display elsewhere: task list/detail show `projectType` (from the task's project) as a badge; filter uses `projectType=` join.

## 5. Default Project Lifecycle

```mermaid
flowchart LR
  A[--migrate] --> B[--seed]
  B -->|no IsDefault row| C[create default project from DefaultProject config]
  B -->|exists| D[leave untouched]
  C --> E[app start]
  D --> E
  E --> F{/health: exactly one default?}
  F -->|yes| G[task creation resolves id via DefaultProjectService]
  F -->|no| H[unhealthy, task creation returns 500 + critical log]
```

## 6. Auth Decision Flow per API Request

```mermaid
flowchart TD
  R[Request via /bff] --> C{cookie present?}
  C -->|no| X1[401]
  C -->|yes| P[BFF adds Bearer, CSRF + Origin check on writes]
  P --> V{JWT valid?}
  V -->|no| X1
  V -->|yes| A{user IsActive?}
  A -->|no| X1
  A -->|yes| Z{policy / resource permission}
  Z -->|denied| X3[403]
  Z -->|allowed| OK[handle request]
```
