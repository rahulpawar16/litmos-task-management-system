// DTO types mirroring docs/architecture/API-Contracts.md exactly. Do not invent fields here.
import type { ProjectType, TaskPriority, TaskStatus, UserRole } from "./enums";

export interface UserResponse {
  id: number;
  fullName: string;
  email: string;
  role: UserRole;
  isActive: boolean;
  createdDate: string;
}

export interface UserLookupItem {
  id: number;
  fullName: string;
}

export interface UserRef {
  id: number;
  fullName: string;
}

export interface TaskResponse {
  id: number;
  title: string;
  description: string | null;
  status: TaskStatus;
  priority: TaskPriority;
  projectType: ProjectType;
  assignedTo: UserRef;
  createdBy: UserRef;
  createdDate: string;
  modifiedDate: string;
  permissions: { canEdit: boolean; canDelete: boolean };
}

export interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface TaskSummaryResponse {
  totalActive: number;
  byStatus: { backlog: number; toDo: number; inProgress: number; done: number };
  byPriority: { low: number; medium: number; high: number; critical: number };
  byProjectType: { billable: number; nonBillable: number };
  assignedToMe: number;
}

/** RFC 7807 problem details returned by the API for every error. */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status: number;
  code?: string;
  detail?: string;
  errors?: Record<string, string[]>;
  traceId?: string;
}
