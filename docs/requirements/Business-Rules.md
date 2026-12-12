# Business Rules

Rules marked **PENDING APPROVAL** are authorization decisions that must be approved before implementation (see PRD §9). Everything else is derived directly from the brief.

## 1. Authentication & Accounts
| ID | Rule |
|----|------|
| BR-AUTH-01 | Only users with `IsActive = true` and correct credentials may sign in. **(A1 — recommended)** |
| BR-AUTH-02 | Self-registration (`/register`) always creates an active user with role `User`. **PENDING (A2)** |
| BR-AUTH-03 | Adding an additional user is restricted to `Admin`. **PENDING (A3)** — alternative: any authenticated user. |
| BR-AUTH-04 | The client can never choose or influence the role; `Admin` exists only via seeding (or a later approved mechanism). |
| BR-AUTH-05 | Email is unique case-insensitively; trimmed and lower-cased for comparison. |
| BR-AUTH-06 | Passwords: ≥8 chars, include upper, lower, digit; stored only as hash. (PRD Q5) |
| BR-AUTH-07 | Inactive users: cannot log in, cannot be assigned tasks, do not appear in the assignee lookup. Their existing tasks remain visible and assigned until reassigned. There is no UI to (de)activate users in this release; `IsActive` is changed only at database level. |
| BR-AUTH-08 | A user cannot be hard-deleted if tasks reference them (FK restrict). |

## 2. Tasks
| ID | Rule |
|----|------|
| BR-TASK-01 | Every task belongs to the default project; `ProjectId` is set by the backend and is immutable by clients. |
| BR-TASK-02 | `CreatedByUserId` = authenticated user at creation; immutable. |
| BR-TASK-03 | `AssignedToUserId` is required and must reference an existing **active** user (self or other). **(A4 — recommended)** |
| BR-TASK-04 | Status ∈ {Backlog, ToDo, InProgress, Done}; Priority ∈ {Low, Medium, High, Critical}. Any status may move to any other (no enforced workflow) — keeps scope small. (PRD Q1) |
| BR-TASK-05 | Title required (1–200 chars); Description ≤4000 chars. (Q12) |
| BR-TASK-06 | `CreatedDate`/`ModifiedDate` set by server in UTC; `ModifiedDate` updates on every change including status change and soft delete. |
| BR-TASK-07 | Soft-deleted tasks are excluded from: list, get-by-id, filters, sorting, summary counts, "assigned to me". They are not restorable via the application. |
| BR-TASK-08 | Visibility: every authenticated user can see all active tasks. **PENDING (A5)** |
| BR-TASK-09 | Edit/status change: task creator, current assignee, or Admin. **PENDING (A6)** |
| BR-TASK-10 | Delete: task creator or Admin. **PENDING (A7)** |
| BR-TASK-11 | Reassigning to an inactive user is rejected; keeping an *already* inactive assignee unchanged during an edit of other fields is allowed. |

## 3. Project & Classification
| ID | Rule |
|----|------|
| BR-PROJ-01 | Exactly one project has `IsDefault = true`; enforced by filtered unique index and seed. |
| BR-PROJ-02 | The default project's `ProjectType` is configured at seed time (default `Billable`); it is not changeable via application. |
| BR-PROJ-03 | **Billable/NonBillable of a task = `Project.ProjectType` of its project.** Tasks have no classification field of their own. **PENDING (A8)** |
| BR-PROJ-04 | Consequence: with one default project all tasks share one classification. Billable/NonBillable filter and dashboard split are implemented to be correct for future multi-project data, but currently one bucket is always zero. (PRD C2) |
| BR-PROJ-05 | The default project cannot be deleted, soft-deleted, or have `IsDefault` cleared through any application path. No project endpoints exist. |
| BR-PROJ-06 | Normal users cannot create or delete projects (no such capability exists for any role). |
| BR-PROJ-07 | If the default project is missing, task creation fails loudly (logged error) rather than auto-creating. |

## 4. Summary
| ID | Rule |
|----|------|
| BR-SUM-01 | Summary counts only `IsDeleted = 0` tasks. |
| BR-SUM-02 | `totalActive` = sum of all statuses (incl. Done and Backlog). "Active" means *not soft-deleted*, not "not done". |
| BR-SUM-03 | `assignedToMe` counts non-deleted tasks assigned to the caller (all statuses). |
| BR-SUM-04 | Computed with parameterized raw SQL; the project-type split joins Task→Project. |

## 5. Validation
| ID | Rule |
|----|------|
| BR-VAL-01 | Enum inputs accepted as defined names only (case-insensitive); numeric values outside the defined set and unknown strings → 400. |
| BR-VAL-02 | Unknown/extra JSON properties (e.g., `role`, `projectId`, `createdByUserId`) are ignored and never bound. |
| BR-VAL-03 | Invalid filter/sort values → 400 (not silently ignored). |

## 6. Questions on Business Rules still open
1. Should a user be allowed to see tasks assigned to others (A5), or is "all tasks" too open for your context?
2. Should reassigning a task require creator/Admin rather than assignee (a variant of A6)?
3. Should "Done" tasks be excluded from `totalActive`? (Currently included; see BR-SUM-02.)
