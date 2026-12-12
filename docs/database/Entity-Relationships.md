# Entity Relationships

```mermaid
erDiagram
    USERS ||--o{ TASKS : "assigned to (AssignedToUserId)"
    USERS ||--o{ TASKS : "created by (CreatedByUserId)"
    PROJECTS ||--o{ TASKS : "contains (ProjectId)"

    USERS {
        int Id PK
        nvarchar FullName
        nvarchar Email UK
        nvarchar PasswordHash
        nvarchar Role "User|Admin"
        bit IsActive
        datetime2 CreatedDate
    }
    PROJECTS {
        int Id PK
        nvarchar Name
        nvarchar Description "nullable"
        nvarchar ProjectType "Billable|NonBillable"
        datetime2 CreatedDate
        datetime2 ModifiedDate
        bit IsDefault "filtered unique where 1"
        bit IsDeleted
    }
    TASKS {
        int Id PK
        int ProjectId FK
        nvarchar Title
        nvarchar Description "nullable"
        nvarchar Status "Backlog|ToDo|InProgress|Done"
        nvarchar Priority "Low|Medium|High|Critical"
        int AssignedToUserId FK
        int CreatedByUserId FK
        datetime2 CreatedDate
        datetime2 ModifiedDate
        bit IsDeleted
    }
```

## Rules in Words
- A task has exactly one project, one assignee, one creator (all required).
- A user can be assignee of many tasks and creator of many; the same user may be both on one task.
- A project has many tasks; today only the default project exists.
- Billable/NonBillable of a task is read through `Task → Project.ProjectType`; Tasks has no classification column.
- All three relationships restrict deletion.

## EF Core Mapping Notes
| Entity | Navigations |
|--------|-------------|
| `User` | `ICollection<TaskItem> AssignedTasks`, `ICollection<TaskItem> CreatedTasks` |
| `Project` | `ICollection<TaskItem> Tasks` |
| `TaskItem` | `Project Project`, `User AssignedTo`, `User CreatedBy` |

```csharp
// intent only (not code to implement yet)
b.HasOne(t => t.AssignedTo).WithMany(u => u.AssignedTasks).HasForeignKey(t => t.AssignedToUserId).OnDelete(DeleteBehavior.Restrict);
b.HasOne(t => t.CreatedBy ).WithMany(u => u.CreatedTasks ).HasForeignKey(t => t.CreatedByUserId ).OnDelete(DeleteBehavior.Restrict);
b.HasOne(t => t.Project   ).WithMany(p => p.Tasks       ).HasForeignKey(t => t.ProjectId       ).OnDelete(DeleteBehavior.Restrict);
```

## Extension Path (not built)
Multiple projects = more `Projects` rows + a project selector in the task form + filtering by `ProjectId`; `Tasks.ProjectId` and the service seam (`DefaultProjectService`) already support it. Possible later additions (project membership, per-task billable override) would be new migrations and require a new PRD decision.
