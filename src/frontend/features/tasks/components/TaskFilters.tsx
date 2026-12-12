"use client";

import type { TaskListQuery } from "@/types/api";
import {
  PROJECT_TYPES,
  TASK_PRIORITIES,
  TASK_STATUSES,
  type ProjectType,
  type TaskPriority,
  type TaskStatus,
} from "@/types/enums";
import type { UserLookupItem } from "@/types/api";
import { PRIORITY_LABELS, PROJECT_TYPE_LABELS, STATUS_LABELS } from "@/utils/format";
import { PAGE_SIZES } from "../taskQuery";

const label = "flex flex-col gap-0.5 text-xs font-semibold text-slate-600";
const field =
  "h-8 rounded-md border border-slate-300 bg-white px-2 text-sm font-normal text-slate-900 focus:border-blue-500 disabled:bg-slate-100";

interface TaskFiltersProps {
  query: TaskListQuery;
  assignees: UserLookupItem[];
  titleFilter: string;
  onTitleFilterChange: (value: string) => void;
  /** Receives only the changed fields; the caller resets the page to 1. */
  onChange: (patch: Partial<TaskListQuery>) => void;
}

export function TaskFilters({
  query,
  assignees,
  titleFilter,
  onTitleFilterChange,
  onChange,
}: TaskFiltersProps) {
  return (
    <form
      className="mb-4 flex flex-wrap items-end gap-x-3 gap-y-2 rounded-xl border border-slate-200 bg-white px-3 py-2 shadow-sm"
      onSubmit={(e) => e.preventDefault()}
      aria-label="Task filters"
    >
      <label className={label}>
        Status
        <select
          className={field}
          value={query.status ?? ""}
          onChange={(e) =>
            onChange({ status: (e.target.value || undefined) as TaskStatus | undefined })
          }
        >
          <option value="">All</option>
          {TASK_STATUSES.map((s) => (
            <option key={s} value={s}>
              {STATUS_LABELS[s]}
            </option>
          ))}
        </select>
      </label>
      <label className={label}>
        Priority
        <select
          className={field}
          value={query.priority ?? ""}
          onChange={(e) =>
            onChange({ priority: (e.target.value || undefined) as TaskPriority | undefined })
          }
        >
          <option value="">All</option>
          {TASK_PRIORITIES.map((p) => (
            <option key={p} value={p}>
              {PRIORITY_LABELS[p]}
            </option>
          ))}
        </select>
      </label>
      <label className={label}>
        Type
        <select
          className={field}
          value={query.projectType ?? ""}
          onChange={(e) =>
            onChange({ projectType: (e.target.value || undefined) as ProjectType | undefined })
          }
        >
          <option value="">All</option>
          {PROJECT_TYPES.map((t) => (
            <option key={t} value={t}>
              {PROJECT_TYPE_LABELS[t]}
            </option>
          ))}
        </select>
      </label>
      <label className={label}>
        Assignee
        <select
          className={field}
          value={query.assignedToUserId ?? ""}
          disabled={query.assignedToMe}
          onChange={(e) =>
            onChange({ assignedToUserId: e.target.value ? Number(e.target.value) : undefined })
          }
        >
          <option value="">Anyone</option>
          {assignees.map((u) => (
            <option key={u.id} value={u.id}>
              {u.fullName}
            </option>
          ))}
        </select>
      </label>
      <label className={label}>
        Sort by
        <select
          className={field}
          value={query.sortBy}
          onChange={(e) => onChange({ sortBy: e.target.value as TaskListQuery["sortBy"] })}
        >
          <option value="createdDate">Created date</option>
          <option value="title">Title</option>
          <option value="priority">Priority</option>
        </select>
      </label>
      <label className={label}>
        Direction
        <select
          className={field}
          value={query.sortDir}
          onChange={(e) => onChange({ sortDir: e.target.value as TaskListQuery["sortDir"] })}
        >
          <option value="desc">Descending</option>
          <option value="asc">Ascending</option>
        </select>
      </label>
      <label className={label}>
        Page size
        <select
          className={field}
          value={query.pageSize}
          onChange={(e) => onChange({ pageSize: Number(e.target.value) })}
        >
          {PAGE_SIZES.map((n) => (
            <option key={n} value={n}>
              {n}
            </option>
          ))}
        </select>
      </label>
      <label className="flex h-8 items-center gap-2 text-xs font-semibold text-slate-600">
        <input
          className="h-4 w-4 accent-blue-600"
          type="checkbox"
          checked={query.assignedToMe === true}
          onChange={(e) =>
            onChange({ assignedToMe: e.target.checked || undefined, assignedToUserId: undefined })
          }
        />
        Assigned to me
      </label>
      <label className={label}>
        Search this page
        <input
          className={`${field} w-56`}
          type="search"
          value={titleFilter}
          onChange={(e) => onTitleFilterChange(e.target.value)}
          placeholder="Filter by title"
        />
      </label>
    </form>
  );
}
