// Mirrors docs/architecture/API-Contracts.md. Enums travel as strings; values are validated by the API.

export const TASK_STATUSES = ["Backlog", "ToDo", "InProgress", "Done"] as const;
export type TaskStatus = (typeof TASK_STATUSES)[number];

export const TASK_PRIORITIES = ["Low", "Medium", "High", "Critical"] as const;
export type TaskPriority = (typeof TASK_PRIORITIES)[number];

export const PROJECT_TYPES = ["Billable", "NonBillable"] as const;
export type ProjectType = (typeof PROJECT_TYPES)[number];

export const USER_ROLES = ["User", "Admin"] as const;
export type UserRole = (typeof USER_ROLES)[number];
