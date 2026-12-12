import type { SortDirection, TaskListQuery, TaskSortBy } from "@/types/api";
import {
  PROJECT_TYPES,
  TASK_PRIORITIES,
  TASK_STATUSES,
  type ProjectType,
  type TaskPriority,
  type TaskStatus,
} from "@/types/enums";

export const PAGE_SIZES = [10, 20, 50] as const;
const SORT_FIELDS: readonly TaskSortBy[] = ["createdDate", "title", "priority"];

function oneOf<T extends string>(allowed: readonly T[], value: string | null): T | undefined {
  return allowed.find((a) => a === value);
}

function positiveInt(value: string | null): number | undefined {
  const n = Number(value);
  return value && Number.isInteger(n) && n > 0 ? n : undefined;
}

/** URL -> typed query. Unknown values are dropped (usability only; the API validates for real). */
export function parseTaskQuery(params: URLSearchParams): TaskListQuery {
  const assignedToMe = params.get("assignedToMe") === "true";
  return {
    status: oneOf<TaskStatus>(TASK_STATUSES, params.get("status")),
    priority: oneOf<TaskPriority>(TASK_PRIORITIES, params.get("priority")),
    projectType: oneOf<ProjectType>(PROJECT_TYPES, params.get("projectType")),
    assignedToMe: assignedToMe || undefined,
    // The API rejects both together, so the "me" filter takes precedence in the UI.
    assignedToUserId: assignedToMe ? undefined : positiveInt(params.get("assignedToUserId")),
    sortBy: oneOf<TaskSortBy>(SORT_FIELDS, params.get("sortBy")) ?? "createdDate",
    sortDir: oneOf<SortDirection>(["asc", "desc"], params.get("sortDir")) ?? "desc",
    page: positiveInt(params.get("page")) ?? 1,
    pageSize: oneOf(PAGE_SIZES.map(String), params.get("pageSize"))
      ? Number(params.get("pageSize"))
      : 20,
  };
}

export function toSearchString(query: TaskListQuery): string {
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query)) {
    if (value !== undefined && value !== "") params.set(key, String(value));
  }
  return params.toString();
}
