# User Roles and Permissions

Two roles only. Matrix reflects the **recommended defaults**; items in the **Approval** column must be confirmed (PRD §9) before implementation.

## Roles
| Role | Description | How obtained |
|------|-------------|--------------|
| `User` | Standard team member. Default for every account created through the application. | Self-registration or add-user form |
| `Admin` | Standard capabilities plus adding users. | **Seeded only**; never selectable by a client |

## Permission Matrix

Legend: ✔ allowed · ✘ denied · ◐ conditional (see note)

| Capability | Anonymous | User | Admin | Approval |
|-----------|:--:|:--:|:--:|:--:|
| Register (`/register`) | ✔ | — | — | A2 |
| Login | ✔ (active users) | ✔ | ✔ | A1 |
| Get current user | ✘ | ✔ | ✔ | — |
| Add additional user (`/users/create`) | ✘ | ✘ | ✔ | **A3** |
| Assignee lookup | ✘ | ✔ | ✔ | Q6 |
| List / filter / sort tasks | ✘ | ✔ (all) | ✔ (all) | **A5** |
| Get task by ID | ✘ | ✔ | ✔ | A5 |
| Create task | ✘ | ✔ | ✔ | — |
| Assign to self | ✘ | ✔ | ✔ | **A4** |
| Assign to another active user | ✘ | ✔ | ✔ | **A4** |
| Update task | ✘ | ◐ creator or assignee | ✔ | **A6** |
| Update task status | ✘ | ◐ creator or assignee | ✔ | **A6** |
| Soft-delete task | ✘ | ◐ creator only | ✔ | **A7** |
| View dashboard / summary | ✘ | ✔ | ✔ | — |
| Create/edit/delete/list projects | ✘ | ✘ | ✘ | Out of scope for everyone |
| Edit/delete/deactivate users via app | ✘ | ✘ | ✘ | Out of scope for everyone |
| Choose a role for a new user | ✘ | ✘ | ✘ | Never |

## Enforcement Rules
1. Authorization is enforced on the backend (policies + resource checks in the service layer); the UI hides unavailable actions but is not trusted.
2. Unauthenticated → **401**. Authenticated but not permitted → **403**. Resource not found or soft-deleted → **404**.
3. Role is read from the JWT claim; token lifetime is short (60 min). Because `IsActive` can change at DB level, the architecture phase will decide between a per-request active check and short-lived tokens (recommended: per-request check, cheap indexed lookup).
4. Resource-based checks (creator/assignee) compare the JWT user id with `CreatedByUserId` / `AssignedToUserId`.

## Decisions Needed From You
| ID | Question | Recommended |
|----|----------|-------------|
| A2 | Public self-registration open to anyone? | Yes, `User` role only |
| A3 | Who may add users? | Admin only |
| A5 | All users see all tasks? | Yes |
| A6 | Who edits? | Creator, assignee, Admin |
| A7 | Who deletes? | Creator, Admin |
| Q3 | First Admin | Seeded, password from local secrets |
